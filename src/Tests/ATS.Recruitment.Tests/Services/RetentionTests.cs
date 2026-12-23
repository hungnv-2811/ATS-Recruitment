using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Xunit;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Tests.Services;

/// <summary>FR-21, FR-23, UC-13, QĐ-C1: dong y va thoi han luu tru.</summary>
public sealed class RetentionTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    /// <param name="spareCv">true: nop bang CV KHONG phai mac dinh (ung vien khong con dung).</param>
    private async Task<(Guid Hr, Guid Candidate, Guid ApplicationId, Guid CvId)> RejectedAsync(bool keep = false, bool spareCv = true)
    {
        var hr = (await _app.RegisterAsync("hr@example.com", "HR")).UserId;
        var candidate = (await _app.RegisterAsync("uv@example.com", fullName: "Tran Thi B")).UserId;
        var job = await _app.CreateJobAsync(hr);
        var cv = await _app.UploadCvAsync(candidate);
        if (spareCv)
        {
            cv = await _app.UploadCvAsync(candidate, name: "CV cu");
        }

        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id, keep);
        var rejected = await _app.Service<IApplicationService>().ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest("Rejected", "Goi 0912345678"));
        Assert.True(rejected.IsSuccess);
        return (hr, candidate, app.Id, cv.Id);
    }

    private Task<RetentionResult> RunAsync() => _app.Service<IRetentionService>().AnonymizeExpiredAsync();

    private Task<JobApplication> LoadAsync() => _app.Db().Set<JobApplication>().SingleAsync();

    [Fact]
    public async Task Ngay_29_con_nguyen_ngay_31_da_an_danh_va_chay_lai_khong_lam_gi_them()
    {
        var (hr, candidate, id, cvId) = await RejectedAsync();
        var filesBefore = _app.Files.Files.Count;

        _app.Clock.Advance(TimeSpan.FromDays(29));
        Assert.Equal(0, (await RunAsync()).ApplicationCount);
        Assert.NotNull((await LoadAsync()).HrNote);

        _app.Clock.Advance(TimeSpan.FromDays(2));
        Assert.Equal(new RetentionResult(1, 1), await RunAsync());
        Assert.Equal(new RetentionResult(0, 0), await RunAsync());

        var saved = await LoadAsync();
        Assert.Null(saved.HrNote);
        Assert.Equal(ApplicationStatus.Rejected, saved.Status);
        Assert.True((await _app.Db().Set<Cv>().SingleAsync(c => c.Id == cvId)).IsErased);
        Assert.Equal(filesBefore - 1, _app.Files.Files.Count);

        // HR: van thay don trong danh sach nhung khong con dinh danh duoc ai.
        var service = _app.Service<IApplicationService>();
        var detail = (await service.GetDetailAsync(hr, id)).Value;
        Assert.Equal(ApplicationService.AnonymizedCandidateName, detail.CandidateName);
        Assert.Null(detail.CandidateEmail);
        Assert.True(detail.IsAnonymized);
        var row = Assert.Single((await service.ListForJobAsync(hr, detail.JobId, null)).Value.Items);
        Assert.Equal(ApplicationService.AnonymizedCandidateName, row.CandidateName);
        Assert.Equal("not_found", (await service.GetCvFileAsync(hr, id)).Error.Code);

        // Ung vien van la chu ho so cua minh.
        Assert.Equal("Tran Thi B", (await service.GetDetailAsync(candidate, id)).Value.CandidateName);
    }

    [Fact]
    public async Task CV_mac_dinh_giu_cho_ung_vien_nhung_HR_khong_tai_duoc()
    {
        var (hr, candidate, id, _) = await RejectedAsync(spareCv: false);
        _app.Clock.Advance(TimeSpan.FromDays(31));

        Assert.Equal(new RetentionResult(1, 0), await RunAsync());

        Assert.True((await _app.Service<IApplicationService>().GetCvFileAsync(hr, id)).IsFailure);
        Assert.True((await _app.Service<IApplicationService>().GetCvFileAsync(candidate, id)).IsSuccess);
    }

    [Fact]
    public async Task Co_dong_y_thi_ngay_31_con_rut_dong_y_thi_lan_chay_ke_tiep_an_danh()
    {
        var (_, candidate, id, _) = await RejectedAsync(keep: true);
        _app.Clock.Advance(TimeSpan.FromDays(31));
        Assert.Equal(0, (await RunAsync()).ApplicationCount);

        var other = await _app.RegisterAsync("khac@example.com");
        Assert.Equal("not_found", (await _app.Service<IApplicationService>().WithdrawKeepConsentAsync(other.UserId, id)).Error.Code);
        Assert.True((await _app.Service<IApplicationService>().WithdrawKeepConsentAsync(candidate, id)).IsSuccess);

        Assert.Equal(1, (await RunAsync()).ApplicationCount);
        Assert.NotNull((await LoadAsync()).KeepConsentAt); // giu bang chung da tung dong y
    }

    [Fact]
    public async Task Co_dong_y_thi_sau_12_thang_van_bi_an_danh()
    {
        await RejectedAsync(keep: true);
        _app.Clock.Now = _app.Clock.Now.AddMonths(12);

        Assert.Equal(1, (await RunAsync()).ApplicationCount);
    }

    [Fact]
    public async Task CV_con_dung_cho_don_khac_chua_het_han_thi_giu()
    {
        var (hr, candidate, _, cvId) = await RejectedAsync();
        var second = await _app.CreateJobAsync(hr, title: "Tin hai");
        await _app.ApplyAsync(candidate, second.Id, cvId);
        _app.Clock.Advance(TimeSpan.FromDays(31));

        Assert.Equal(new RetentionResult(1, 0), await RunAsync());
        Assert.False((await _app.Db().Set<Cv>().SingleAsync(c => c.Id == cvId)).IsErased);
    }

    [Fact]
    public async Task Tai_CV_khong_dong_y_thi_tu_choi_va_khong_luu_gi()
    {
        var candidate = await _app.RegisterAsync("uv@example.com");
        using var content = new MemoryStream(new byte[100]);

        var result = await _app.Service<ICvService>().UploadAsync(
            candidate.UserId, new UploadCvCommand("CV", "cv.pdf", 100, content, Consent: false));

        Assert.Equal("validation", result.Error.Code);
        Assert.Empty(_app.Files.Files);
        Assert.Equal(0, await _app.Db().Set<Cv>().CountAsync());
    }

    [Fact]
    public async Task Mac_dinh_khong_dong_y_giu_ho_so_va_CV_co_moc_dong_y()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var candidate = await _app.RegisterAsync("uv@example.com");
        var job = await _app.CreateJobAsync(hr.UserId);
        var cv = await _app.UploadCvAsync(candidate.UserId);

        var app = (await _app.Service<IApplicationService>().ApplyAsync(candidate.UserId, new ApplyRequest(job.Id, cv.Id))).Value;

        Assert.False(app.KeepForFuture);
        Assert.Equal(_app.Clock.Now, (await _app.Db().Set<Cv>().SingleAsync()).ConsentedAt);
    }
}
