using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ATS.Recruitment.Tests.Services;

/// <summary>FR-23: server ep dong y; CV cu khong tu duoc coi la da dong y.</summary>
public sealed class ConsentTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("cv-2000-01")]
    public async Task Thieu_hoac_sai_phien_ban_thi_khong_luu_file_khong_tao_CV(string? version)
    {
        var candidate = (await _app.RegisterAsync("uv@x.test")).UserId;
        using var content = new MemoryStream(new byte[10]);

        var result = await _app.Service<ICvService>()
            .UploadAsync(candidate, new UploadCvCommand("CV", "cv.pdf", 10, content, version));
        var built = await _app.Service<ICvService>()
            .CreateAsync(candidate, new CvForm("CV", "Nguyen Van A", "uv@x.test", null, null, null, null, null, null, "C#", null) { ConsentVersion = version });

        Assert.Equal(ConsentNotice.CvConsentRequired, result.Error.Message);
        Assert.Equal(ConsentNotice.CvConsentRequired, built.Error.Message);
        Assert.Empty(_app.Files.Files);
        Assert.Empty(await _app.Db().Set<Cv>().ToListAsync());
    }

    [Fact]
    public async Task Tai_len_luu_thoi_diem_va_phien_ban()
    {
        var candidate = (await _app.RegisterAsync("uv@x.test")).UserId;

        var cv = await _app.UploadCvAsync(candidate);

        var row = (await _app.Db().Set<Cv>().FindAsync(cv.Id))!;
        Assert.Equal(_app.Clock.Now, row.ConsentedAt);
        Assert.Equal(ConsentNotice.CvProcessingVersion, row.ConsentVersion);
    }

    [Fact]
    public async Task CV_cu_chua_dong_y_thi_khong_nop_duoc_cho_toi_khi_chinh_chu_dong_y()
    {
        var hr = (await _app.RegisterAsync("hr@x.test", "HR")).UserId;
        var candidate = (await _app.RegisterAsync("uv@x.test")).UserId;
        var other = (await _app.RegisterAsync("khac@x.test")).UserId;
        var job = await _app.CreateJobAsync(hr);
        var cv = await _app.UploadCvAsync(candidate);

        // Gia lap dong du lieu co truoc migration: hai cot dong y la NULL.
        var db = _app.Db();
        var row = (await db.Set<Cv>().FindAsync(cv.Id))!;
        db.Entry(row).Property(c => c.ConsentedAt).CurrentValue = null;
        db.Entry(row).Property(c => c.ConsentVersion).CurrentValue = null;
        await db.SaveChangesAsync();

        Assert.False(Assert.Single((await _app.Service<ICvService>().ListAsync(candidate)).Value).HasConsent);
        var apply = () => _app.Service<IApplicationService>().ApplyAsync(candidate, new ApplyRequest(job.Id, cv.Id));
        Assert.True((await apply()).IsFailure);

        var service = _app.Service<ICvService>();
        Assert.True((await service.ConsentAsync(other, cv.Id, ConsentNotice.CvProcessingVersion)).IsFailure);
        Assert.True((await service.ConsentAsync(candidate, cv.Id, null)).IsFailure);
        Assert.True((await apply()).IsFailure);

        Assert.True((await _app.Service<ICvService>().ConsentAsync(candidate, cv.Id, ConsentNotice.CvProcessingVersion)).IsSuccess);
        Assert.True((await apply()).IsSuccess);
    }
}
