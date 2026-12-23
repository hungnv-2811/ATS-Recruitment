using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using ATS.Worker;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Tests.Services;

/// <summary>UC-13 / FR-21: xoa khong hoan tac duoc nen test ca phan KHONG duoc xoa.</summary>
public sealed class RetentionTests : IDisposable
{
    private readonly TestApp _app = new();
    private Guid _hr;
    private Guid _candidate;

    public void Dispose() => _app.Dispose();

    private async Task SeedAsync()
    {
        _hr = (await _app.RegisterAsync("hr@x.test", "HR", "Le Thi HR")).UserId;
        _candidate = (await _app.RegisterAsync("uv@x.test")).UserId;
    }

    private async Task<ApplicationDto> RejectedAsync(Guid cvId, bool keep = false)
    {
        var job = await _app.CreateJobAsync(_hr);
        var applied = await _app.Service<IApplicationService>().ApplyAsync(_candidate, new ApplyRequest(job.Id, cvId, keep));
        Assert.True(applied.IsSuccess, applied.IsFailure ? applied.Error.Message : null);
        var rejected = await _app.Service<IApplicationService>()
            .ChangeStatusAsync(_hr, applied.Value.Id, new ChangeStatusRequest("Rejected", "ghi chu rieng"));
        Assert.True(rejected.IsSuccess, rejected.IsFailure ? rejected.Error.Message : null);
        return applied.Value;
    }

    /// <summary>CV thu hai = khong phai mac dinh, loai duy nhat UC-13 xoa noi dung.</summary>
    private async Task<CvDto> SpareCvAsync()
    {
        await _app.UploadCvAsync(_candidate, "CV mac dinh");
        return await _app.UploadCvAsync(_candidate, "CV phu");
    }

    private Task<RetentionResult> RunAsync(bool dryRun = false)
        => _app.Service<RetentionService>().RunAsync(RetentionPolicy.Default, dryRun);

    private async Task<(bool Anonymized, bool CvErased, int Files)> StateAsync(ApplicationDto application)
    {
        var db = _app.Db();
        var row = (await db.Set<JobApplication>().FindAsync(application.Id))!;
        var cv = (await db.Set<Cv>().FindAsync(row.CvId))!;
        return (row.IsAnonymized, cv.IsErased, _app.Files.Files.Count);
    }

    [Fact]
    public async Task Ngay_29_khong_lam_gi_ngay_30_an_danh_va_chay_lai_khong_lam_them()
    {
        await SeedAsync();
        var cv = await SpareCvAsync();
        var application = await RejectedAsync(cv.Id);

        _app.Clock.Advance(TimeSpan.FromDays(30) - TimeSpan.FromSeconds(1));
        Assert.Equal(new RetentionResult(false, 0, 0, 0), await RunAsync());
        Assert.Equal((false, false, 2), await StateAsync(application));

        _app.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(new RetentionResult(false, 1, 1, 0), await RunAsync());
        Assert.Equal((true, true, 1), await StateAsync(application));
        Assert.Equal(new RetentionResult(false, 0, 0, 0), await RunAsync());

        var detail = (await _app.Service<IApplicationService>().GetDetailAsync(_hr, application.Id)).Value;
        Assert.True(detail.IsAnonymized);
        Assert.DoesNotContain("Nguyen Van A", detail.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("uv@x.test", detail.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("ghi chu rieng", detail.ToString(), StringComparison.Ordinal);
        Assert.True((await _app.Service<IApplicationService>().GetCvFileAsync(_hr, application.Id)).IsFailure);

        // Ung vien van con tai khoan va CV con lai.
        Assert.Equal("CV mac dinh", Assert.Single((await _app.Service<ICvService>().ListAsync(_candidate)).Value).Name);
    }

    [Fact]
    public async Task Tat_va_DryRun_khong_xoa_gi_chi_Delete_moi_xoa()
    {
        await SeedAsync();
        var cv = await SpareCvAsync();
        var application = await RejectedAsync(cv.Id);
        _app.Clock.Advance(TimeSpan.FromDays(400));

        // Mac dinh, "Off" va gia tri go sai deu la TAT.
        Assert.Equal("Off", new RetentionWorkerOptions().Mode);
        foreach (var mode in new[] { new RetentionWorkerOptions().Mode, "", "true", "Delte" })
        {
            Assert.Null(await Worker(mode).RunOnceAsync(default));
        }

        Assert.Equal(new RetentionResult(true, 1, 1, 0), await Worker("DryRun").RunOnceAsync(default));
        Assert.Equal((false, false, 2), await StateAsync(application));

        Assert.Equal(new RetentionResult(false, 1, 1, 0), await Worker("Delete").RunOnceAsync(default));
        Assert.Equal((true, true, 1), await StateAsync(application));
    }

    [Fact]
    public async Task Thoi_han_0_ngay_bi_tu_choi()
        => await Assert.ThrowsAsync<InvalidOperationException>(
            () => Worker("Delete", days: 0).RunOnceAsync(default));

    [Fact]
    public async Task CV_mac_dinh_duoc_giu_du_don_da_an_danh()
    {
        await SeedAsync();
        var cv = await _app.UploadCvAsync(_candidate);
        var application = await RejectedAsync(cv.Id);
        _app.Clock.Advance(TimeSpan.FromDays(30));

        Assert.Equal(new RetentionResult(false, 1, 0, 0), await RunAsync());
        Assert.Equal((true, false, 1), await StateAsync(application));
    }

    [Fact]
    public async Task CV_con_don_dang_xu_ly_thi_khong_xoa()
    {
        await SeedAsync();
        var cv = await SpareCvAsync();
        var application = await RejectedAsync(cv.Id);
        await _app.ApplyAsync(_candidate, (await _app.CreateJobAsync(_hr, title: "Tin khac")).Id, cv.Id);
        _app.Clock.Advance(TimeSpan.FromDays(30));

        Assert.Equal(new RetentionResult(false, 1, 0, 0), await RunAsync());
        Assert.Equal((true, false, 2), await StateAsync(application));
    }

    [Fact]
    public async Task Khong_thay_file_thi_bo_qua_don_do()
    {
        await SeedAsync();
        var cv = await SpareCvAsync();
        var application = await RejectedAsync(cv.Id);
        _app.Files.Files.Clear();
        _app.Clock.Advance(TimeSpan.FromDays(30));

        Assert.Equal(new RetentionResult(false, 0, 0, 1), await RunAsync());
        Assert.Equal((false, false, 0), await StateAsync(application));
    }

    [Fact]
    public async Task Dong_y_giu_thi_qua_30_ngay_van_con_rut_thi_den_han_ngay()
    {
        await SeedAsync();
        var cv = await SpareCvAsync();
        var application = await RejectedAsync(cv.Id, keep: true);
        _app.Clock.Advance(TimeSpan.FromDays(45));
        Assert.Equal(0, (await RunAsync()).Applications);

        var other = (await _app.RegisterAsync("khac@x.test")).UserId;
        Assert.True((await _app.Service<IApplicationService>().WithdrawKeepConsentAsync(other, application.Id)).IsFailure);
        Assert.Equal(0, (await RunAsync()).Applications);

        Assert.True((await _app.Service<IApplicationService>().WithdrawKeepConsentAsync(_candidate, application.Id)).IsSuccess);
        Assert.Equal(new RetentionResult(false, 1, 1, 0), await RunAsync());
    }

    private RetentionWorker Worker(string mode, int days = 30)
        => new(
            _app.Scopes,
            Options.Create(new RetentionWorkerOptions { Mode = mode, RejectedRetentionDays = days }),
            NullLogger<RetentionWorker>.Instance);
}
