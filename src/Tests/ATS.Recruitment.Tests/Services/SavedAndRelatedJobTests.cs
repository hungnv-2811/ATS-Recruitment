using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.Recruitment.Tests.Support;
using Xunit;

namespace ATS.Recruitment.Tests.Services;

/// <summary>Luu tin, viec lam lien quan, ung vien tai lai CV cua minh.</summary>
public sealed class SavedAndRelatedJobTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    private IJobService Jobs => _app.Service<IJobService>();

    [Fact]
    public async Task Luu_va_bo_luu_goi_lai_van_thanh_cong_va_rieng_tung_ung_vien()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var first = await _app.RegisterAsync("c1@example.com");
        var second = await _app.RegisterAsync("c2@example.com");
        var older = await _app.CreateJobAsync(hr.UserId, title: "Tin luu truoc");
        var newer = await _app.CreateJobAsync(hr.UserId, title: "Tin luu sau");

        Assert.True((await Jobs.SaveAsync(first.UserId, older.Id)).IsSuccess);
        _app.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True((await Jobs.SaveAsync(first.UserId, newer.Id)).IsSuccess);
        Assert.True((await Jobs.SaveAsync(first.UserId, older.Id)).IsSuccess);

        var mine = (await Jobs.ListSavedAsync(first.UserId)).Value;
        Assert.Equal([newer.Id, older.Id], mine.Select(s => s.JobId));
        Assert.Empty((await Jobs.ListSavedAsync(second.UserId)).Value);

        // Nguoi khac bo luu khong dong toi danh sach cua minh.
        Assert.True((await Jobs.UnsaveAsync(second.UserId, older.Id)).IsSuccess);
        Assert.True((await Jobs.UnsaveAsync(first.UserId, newer.Id)).IsSuccess);
        Assert.True((await Jobs.UnsaveAsync(first.UserId, newer.Id)).IsSuccess);
        Assert.Equal(older.Id, Assert.Single((await Jobs.ListSavedAsync(first.UserId)).Value).JobId);

        Assert.Equal("not_found", (await Jobs.ListSavedAsync(hr.UserId)).Error.Code);
        Assert.Equal("not_found", (await Jobs.SaveAsync(hr.UserId, older.Id)).Error.Code);
    }

    [Fact]
    public async Task Tin_dong_hoac_het_han_van_nam_trong_danh_sach_nhung_tin_dong_chi_nguoi_da_nop_mo_duoc()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var applicant = await _app.RegisterAsync("c1@example.com");
        var other = await _app.RegisterAsync("c2@example.com");
        var closing = await _app.CreateJobAsync(hr.UserId, title: "Sap dong");
        var expiring = await _app.CreateJobAsync(hr.UserId, title: "Sap het han");
        var draft = await _app.CreateJobAsync(hr.UserId, publish: false);
        var today = DateOnly.FromDateTime(_app.Clock.Now.Date);
        await Jobs.UpdateAsync(hr.UserId, expiring.Id, new UpdateJobRequest(null, null, null, null, null, Deadline: today));
        var cv = await _app.UploadCvAsync(applicant.UserId);
        await _app.ApplyAsync(applicant.UserId, closing.Id, cv.Id);
        foreach (var candidate in new[] { applicant.UserId, other.UserId })
        {
            await Jobs.SaveAsync(candidate, closing.Id);
            await Jobs.SaveAsync(candidate, expiring.Id);
        }

        Assert.Equal("not_found", (await Jobs.SaveAsync(other.UserId, draft.Id)).Error.Code);

        await Jobs.CloseAsync(hr.UserId, closing.Id);
        _app.Clock.Advance(TimeSpan.FromDays(2));

        var seenByOther = (await Jobs.ListSavedAsync(other.UserId)).Value.ToDictionary(s => s.JobId);
        Assert.Equal("Closed", seenByOther[closing.Id].Status);
        Assert.False(seenByOther[closing.Id].CanView);
        Assert.True(seenByOther[expiring.Id] is { Status: "Open", IsExpired: true, CanView: true });
        Assert.True((await Jobs.ListSavedAsync(applicant.UserId)).Value.Single(s => s.JobId == closing.Id).CanView);
        Assert.Equal("not_found", (await Jobs.GetAsync(closing.Id, other.UserId)).Error.Code);

        // Tin da dong: nguoi chua nop khong luu moi duoc (khong xac nhan tin con ton tai).
        await Jobs.UnsaveAsync(other.UserId, closing.Id);
        Assert.Equal("not_found", (await Jobs.SaveAsync(other.UserId, closing.Id)).Error.Code);
    }

    [Fact]
    public async Task Lien_quan_chi_gom_tin_dang_nhan_ho_so_va_xep_theo_hinh_thuc_dia_diem_tu_khoa()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var current = await CreateAsync(hr.UserId, "Backend .NET", "C#, PostgreSQL", "Ha Noi", "FullTime");
        var sameAll = await CreateAsync(hr.UserId, "Senior .NET", "C#, PostgreSQL", "ha noi", "FullTime");
        var samePlace = await CreateAsync(hr.UserId, "Ke toan", "Excel", "Ha Noi", "FullTime");
        var otherPlace = await CreateAsync(hr.UserId, "Backend .NET", "C#, PostgreSQL", "Da Nang", "FullTime");
        var otherType = await CreateAsync(hr.UserId, "Backend .NET", "C#, PostgreSQL", "Ha Noi", "Contract");
        await CreateAsync(hr.UserId, "Backend .NET", "C#", "Ha Noi", "FullTime", publish: false);
        var closed = await CreateAsync(hr.UserId, "Backend .NET", "C#", "Ha Noi", "FullTime");
        await Jobs.CloseAsync(hr.UserId, closed.Id);
        var expired = await CreateAsync(hr.UserId, "Backend .NET", "C#", "Ha Noi", "FullTime");
        await Jobs.UpdateAsync(
            hr.UserId, expired.Id,
            new UpdateJobRequest(null, null, null, null, null, Deadline: DateOnly.FromDateTime(_app.Clock.Now.Date)));
        _app.Clock.Advance(TimeSpan.FromDays(2));

        var related = (await Jobs.RelatedAsync(current.Id, null, 5)).Value;

        Assert.Equal([sameAll.Id, samePlace.Id, otherPlace.Id, otherType.Id], related.Select(j => j.Id));
        Assert.Equal(sameAll.Id, Assert.Single((await Jobs.RelatedAsync(current.Id, null, 1)).Value).Id);
        Assert.Single((await Jobs.RelatedAsync(current.Id, null, 0)).Value);

        // Tin goc khong xem duoc thi khong lo goi y; chu tin van xem duoc.
        Assert.Equal("not_found", (await Jobs.RelatedAsync(closed.Id, null, 5)).Error.Code);
        Assert.NotEmpty((await Jobs.RelatedAsync(closed.Id, hr.UserId, 5)).Value);
    }

    [Fact]
    public async Task Truy_van_ung_vien_lien_quan_gioi_han_ngay_o_DB_va_giu_tin_uu_tien()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var current = await CreateAsync(hr.UserId, "Backend .NET", "C#", "Ha Noi", "FullTime");
        var sameBoth = await CreateAsync(hr.UserId, "Ke toan", "Excel", "HA NOI", "FullTime");
        var sameType = await CreateAsync(hr.UserId, "Ke toan", "Excel", "Da Nang", "FullTime");
        var samePlace = await CreateAsync(hr.UserId, "Ke toan", "Excel", "Ha Noi", "Contract");
        var none = await CreateAsync(hr.UserId, "Ke toan", "Excel", "Da Nang", "Contract");
        var source = (await _app.Service<IJobRepository>().GetByIdAsync(current.Id))!;
        var today = Job.VietnamDate(_app.Clock.Now);

        var two = await _app.Service<IJobRepository>().ListRelatedCandidatesAsync(source, today, 2);
        var all = await _app.Service<IJobRepository>().ListRelatedCandidatesAsync(source, today, 50);

        // Tin moi nhat (none) khong chen duoc len truoc tin cung hinh thuc; tin dang xem khong chiem cho.
        Assert.Equal([sameBoth.Id, sameType.Id], two.Select(j => j.Id));
        Assert.Equal([sameBoth.Id, sameType.Id, samePlace.Id, none.Id], all.Select(j => j.Id));
    }

    [Fact]
    public async Task Vuot_gioi_han_ung_vien_van_du_take_va_tin_cu_cung_dia_diem_van_dung_dau()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var current = await CreateAsync(hr.UserId, "Backend .NET", "C#", "Ha Noi", "FullTime");
        var oldPriority = await CreateAsync(hr.UserId, "Ke toan", "Excel", "Ha Noi", "FullTime");
        var oldKeyword = await CreateAsync(hr.UserId, "Backend .NET", "C#", "Da Nang", "Contract");
        for (var i = 0; i < JobService.RelatedCandidateLimit; i++)
        {
            await CreateAsync(hr.UserId, "Ke toan", "Excel", "Da Nang", "Contract");
        }

        var related = (await Jobs.RelatedAsync(current.Id, null, 5)).Value;

        Assert.Equal(5, related.Count);
        Assert.Equal(oldPriority.Id, related[0].Id);
        // Gioi han da ghi (shortcut): tin cu trung tu khoa nam ngoai nhom ung vien thi khong duoc xet.
        Assert.DoesNotContain(related, j => j.Id == oldKeyword.Id);
    }

    [Fact]
    public async Task Ung_vien_chi_tai_duoc_CV_cua_chinh_minh()
    {
        var owner = await _app.RegisterAsync("c1@example.com");
        var other = await _app.RegisterAsync("c2@example.com");
        var cv = await _app.UploadCvAsync(owner.UserId, name: "CV cua toi", size: 1234);
        var service = _app.Service<ICvService>();

        var file = (await service.GetFileAsync(owner.UserId, cv.Id)).Value;

        Assert.Equal("CV cua toi.pdf", file.FileName);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal(1234, file.Content.Length);
        Assert.Equal("not_found", (await service.GetFileAsync(other.UserId, cv.Id)).Error.Code);
    }

    private async Task<JobDto> CreateAsync(
        Guid hrUserId, string title, string requirements, string location, string type, bool publish = true)
    {
        _app.Clock.Advance(TimeSpan.FromSeconds(1));
        var result = await Jobs.CreateAsync(
            hrUserId, new CreateJobRequest(title, "Mo ta", requirements, location, type, publish));
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        return result.Value;
    }
}
