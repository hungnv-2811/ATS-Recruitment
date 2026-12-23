using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static ATS.Recruitment.Tests.Support.TestImages;

namespace ATS.Recruitment.Tests.Services;

/// <summary>Theo doi HR va anh tin tuyen dung.</summary>
public sealed class HrFollowAndJobImageTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    private IJobService Jobs => _app.Service<IJobService>();

    private async Task<Result> UploadAsync(Guid hrUserId, Guid jobId, byte[] content)
    {
        using var stream = new MemoryStream(content);
        var result = await Jobs.SetImageAsync(hrUserId, jobId, new UploadJobImageCommand(content.Length, stream));
        return new Result(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
    }

    private sealed record Result(bool Ok, string? Code);

    [Fact]
    public async Task Theo_doi_HR_goi_lai_van_thanh_cong_rieng_tung_ung_vien_va_chi_liet_ke_tin_dang_mo()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR", "Chi HR");
        var otherHr = await _app.RegisterAsync("hr2@example.com", "HR", "HR Khac");
        var first = await _app.RegisterAsync("c1@example.com");
        var second = await _app.RegisterAsync("c2@example.com");

        var expiring = await _app.CreateJobAsync(hr.UserId, title: "Sap het han");
        var today = DateOnly.FromDateTime(_app.Clock.Now.Date);
        await Jobs.UpdateAsync(hr.UserId, expiring.Id, new UpdateJobRequest(null, null, null, null, null, Deadline: today));
        var closing = await _app.CreateJobAsync(hr.UserId, title: "Sap dong");
        var draft = await _app.CreateJobAsync(hr.UserId, publish: false);
        var older = await _app.CreateJobAsync(hr.UserId, title: "Cu");
        _app.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await _app.CreateJobAsync(hr.UserId, title: "Moi");
        await _app.CreateJobAsync(otherHr.UserId, title: "Cua HR khac");

        var seen = (await Jobs.GetHrAsync(first.UserId, older.Id)).Value;
        Assert.Equal("Chi HR", seen.FullName);
        Assert.False(seen.IsFollowed);
        Assert.NotEqual(hr.UserId, seen.HrId);
        Assert.Equal("not_found", (await Jobs.GetHrAsync(first.UserId, draft.Id)).Error.Code);

        Assert.True((await Jobs.FollowHrAsync(first.UserId, seen.HrId)).IsSuccess);
        Assert.True((await Jobs.FollowHrAsync(first.UserId, seen.HrId)).IsSuccess);
        Assert.True((await Jobs.GetHrAsync(first.UserId, older.Id)).Value.IsFollowed);
        Assert.False((await Jobs.GetHrAsync(second.UserId, older.Id)).Value.IsFollowed);
        Assert.Equal(seen.HrId, Assert.Single((await Jobs.ListFollowedHrsAsync(first.UserId)).Value).HrId);
        Assert.Empty((await Jobs.ListFollowedHrsAsync(second.UserId)).Value);
        Assert.Equal(0, (await Jobs.ListFollowedHrJobsAsync(second.UserId, 1, 20)).Value.Total);

        // Id la HrProfile.Id: dua user id cua HR vao thi khong theo doi duoc.
        Assert.Equal("not_found", (await Jobs.FollowHrAsync(first.UserId, hr.UserId)).Error.Code);
        Assert.Equal("not_found", (await Jobs.FollowHrAsync(hr.UserId, seen.HrId)).Error.Code);

        await Jobs.CloseAsync(hr.UserId, closing.Id);
        _app.Clock.Advance(TimeSpan.FromDays(2));

        var page1 = (await Jobs.ListFollowedHrJobsAsync(first.UserId, 1, 1)).Value;
        var page2 = (await Jobs.ListFollowedHrJobsAsync(first.UserId, 2, 1)).Value;
        Assert.Equal(2, page1.Total);
        Assert.Equal(newer.Id, Assert.Single(page1.Items).Job.Id);
        Assert.Equal(older.Id, Assert.Single(page2.Items).Job.Id);
        Assert.Equal(seen.HrId, page1.Items[0].HrId);

        Assert.True((await Jobs.UnfollowHrAsync(second.UserId, seen.HrId)).IsSuccess);
        Assert.Single((await Jobs.ListFollowedHrsAsync(first.UserId)).Value);
        Assert.True((await Jobs.UnfollowHrAsync(first.UserId, seen.HrId)).IsSuccess);
        Assert.True((await Jobs.UnfollowHrAsync(first.UserId, seen.HrId)).IsSuccess);
        Assert.Empty((await Jobs.ListFollowedHrsAsync(first.UserId)).Value);
    }

    [Fact]
    public async Task Chi_chu_tin_tai_thay_xoa_anh_va_file_gia_hay_qua_co_khong_duoc_luu()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var otherHr = await _app.RegisterAsync("hr2@example.com", "HR");
        var job = await _app.CreateJobAsync(hr.UserId);
        Assert.Null(job.ImageVersion);

        Assert.Equal("forbidden", (await UploadAsync(otherHr.UserId, job.Id, Png())).Code);
        Assert.Equal("validation", (await UploadAsync(hr.UserId, job.Id, "<html>"u8.ToArray())).Code);
        Assert.Equal("validation", (await UploadAsync(hr.UserId, job.Id, [])).Code);
        Assert.Equal("validation", (await UploadAsync(hr.UserId, job.Id, Png(JobImage.MaxBytes + 1))).Code);
        // Do dai khai bao noi doi: van kiem tren byte that.
        using (var big = new MemoryStream(Png(JobImage.MaxBytes + 1)))
        {
            Assert.Equal("validation", (await Jobs.SetImageAsync(hr.UserId, job.Id, new UploadJobImageCommand(10, big))).Error.Code);
        }

        Assert.Empty(_app.Files.Files);

        Assert.True((await UploadAsync(hr.UserId, job.Id, Png(JobImage.MaxBytes))).Ok);
        var first = Assert.Single(_app.Files.Files).Key;
        Assert.EndsWith(".png", first, StringComparison.Ordinal);

        var withGps = Join([0xFF, 0xD8], Segment(0xE1, [.. "Exif\0\0"u8, .. Tiff(1, bigEndian: true)]), Jpeg()[2..]);
        Assert.True((await UploadAsync(hr.UserId, job.Id, withGps)).Ok);
        Assert.Equal(Jpeg(), Assert.Single(_app.Files.Files).Value); // ban luu khong con EXIF/GPS
        var second = Assert.Single(_app.Files.Files).Key;
        Assert.NotEqual(first, second);
        Assert.EndsWith(".jpg", second, StringComparison.Ordinal);
        Assert.Equal(Path.GetFileNameWithoutExtension(second), (await Jobs.GetAsync(job.Id, null)).Value.ImageVersion);

        Assert.Equal("forbidden", (await Jobs.RemoveImageAsync(otherHr.UserId, job.Id)).Error.Code);
        Assert.Single(_app.Files.Files);
        Assert.True((await Jobs.RemoveImageAsync(hr.UserId, job.Id)).IsSuccess);
        Assert.True((await Jobs.RemoveImageAsync(hr.UserId, job.Id)).IsSuccess);
        Assert.Empty(_app.Files.Files);
        Assert.Equal("not_found", (await Jobs.GetImageAsync(job.Id, hr.UserId)).Error.Code);
    }

    [Fact]
    public async Task Anh_tin_nhap_va_tin_dong_chi_nguoi_xem_duoc_tin_moi_lay_duoc()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var applicant = await _app.RegisterAsync("c1@example.com");
        var other = await _app.RegisterAsync("c2@example.com");
        var draft = await _app.CreateJobAsync(hr.UserId, publish: false);
        var closing = await _app.CreateJobAsync(hr.UserId);
        await UploadAsync(hr.UserId, draft.Id, Png());
        await UploadAsync(hr.UserId, closing.Id, WebP());

        Assert.Equal("not_found", (await Jobs.GetImageAsync(draft.Id, null)).Error.Code);
        Assert.Equal("not_found", (await Jobs.GetImageAsync(draft.Id, other.UserId)).Error.Code);
        Assert.True((await Jobs.GetImageAsync(draft.Id, hr.UserId)).IsSuccess);
        Assert.Equal("image/webp", (await Jobs.GetImageAsync(closing.Id, null)).Value.ContentType);

        var cv = await _app.UploadCvAsync(applicant.UserId);
        await _app.ApplyAsync(applicant.UserId, closing.Id, cv.Id);
        await Jobs.SaveAsync(other.UserId, closing.Id);
        Assert.NotNull(Assert.Single((await Jobs.ListSavedAsync(other.UserId)).Value).ImageVersion);
        await Jobs.CloseAsync(hr.UserId, closing.Id);

        Assert.Equal("not_found", (await Jobs.GetImageAsync(closing.Id, null)).Error.Code);
        Assert.Equal("not_found", (await Jobs.GetImageAsync(closing.Id, other.UserId)).Error.Code);
        Assert.True((await Jobs.GetImageAsync(closing.Id, applicant.UserId)).IsSuccess);
        Assert.True((await Jobs.GetImageAsync(closing.Id, hr.UserId)).IsSuccess);
        Assert.Null(Assert.Single((await Jobs.ListSavedAsync(other.UserId)).Value).ImageVersion);

        // Tin da dong: khong thay anh duoc (file moi khong duoc de lai), nhung van go duoc.
        var before = _app.Files.Files.Keys.Order().ToList();
        Assert.Equal("validation", (await UploadAsync(hr.UserId, closing.Id, Png())).Code);
        Assert.Equal(before, _app.Files.Files.Keys.Order().ToList());
        Assert.True((await Jobs.RemoveImageAsync(hr.UserId, closing.Id)).IsSuccess);
        Assert.Null((await _app.Db().Set<Job>().SingleAsync(j => j.Id == closing.Id)).ImagePath);
    }
}
