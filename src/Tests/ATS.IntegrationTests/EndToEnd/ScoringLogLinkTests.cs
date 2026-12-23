using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ATS.AiScreening.Domain.Entities;
using ATS.Persistence;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>
/// Nhat ky cham la du lieu gia danh: xoa du lieu ung vien phai cat lien ket. Chay bang wiring THAT de bat
/// loi "job khong goi" hoac "dang ky nham ban NoOp".
/// </summary>
public sealed class ScoringLogLinkTests : IClassFixture<E2eApiFactory>
{
    private readonly E2eApiFactory _factory;

    public ScoringLogLinkTests(E2eApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Job_retention_cat_lien_ket_cua_ho_so_het_han_DryRun_thi_khong()
    {
        var (hr, jobId) = await CreateJobAsync();
        var (candidate, _, cvId) = await CandidateWithCvAsync();
        var (other, otherId, otherCv) = await CandidateWithCvAsync();
        await PreviewAsync(candidate, cvId, jobId);
        await PreviewAsync(other, otherCv, jobId);
        var applied = await candidate.PostAsJsonAsync("/api/applications", new { jobId, cvId });
        Assert.Equal(HttpStatusCode.Created, applied.StatusCode);
        var applicationId = (await applied.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(1, await _factory.RunWorkerAsync());
        var rejected = await hr.PatchAsJsonAsync($"/api/applications/{applicationId}/status", new { status = "Rejected" });
        Assert.Equal(HttpStatusCode.NoContent, rejected.StatusCode);

        await RunRetentionAsync(dryRun: true);
        Assert.All(await LogsAsync(jobId), r => Assert.NotNull(r.UserId));

        await RunRetentionAsync(dryRun: false);

        var rows = await LogsAsync(jobId);
        Assert.Equal(3, rows.Count); // khong xoa dong
        var untouched = Assert.Single(rows, r => r.AnonymizedAt is null);
        Assert.Equal((otherId, otherCv), (untouched.UserId!.Value, untouched.CvId!.Value));
        Assert.All(rows.Where(r => r.AnonymizedAt is not null), r => Assert.True(r is { UserId: null, CvId: null, ApplicationId: null }));
    }

    [Fact]
    public async Task Ung_vien_tu_xoa_du_lieu_thi_nhat_ky_mat_lien_ket()
    {
        var (_, jobId) = await CreateJobAsync();
        var (candidate, _, cvId) = await CandidateWithCvAsync();
        await PreviewAsync(candidate, cvId, jobId);

        var deleted = await candidate.PostAsJsonAsync("/api/me/delete", new { password = "Matkhau@123" });

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var row = Assert.Single(await LogsAsync(jobId));
        Assert.True(row is { UserId: null, CvId: null, ApplicationId: null, AnonymizedAt: not null });
    }

    private async Task<(HttpClient Hr, Guid JobId)> CreateJobAsync()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Nhat Ky");
        var created = await hr.PostAsJsonAsync("/api/jobs", new
        {
            title = "Backend",
            description = "API",
            requirements = "C#, PostgreSQL",
            location = "Ha Noi",
            employmentType = "FullTime",
            publish = true,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (hr, (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
    }

    private async Task<(HttpClient Client, Guid UserId, Guid CvId)> CandidateWithCvAsync()
    {
        var (client, userId, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Nhat Ky");
        using var form = DocxBuilder.UploadForm(DocxBuilder.Build("3 nam kinh nghiem C#, PostgreSQL"), "CV");
        var response = await client.PostAsync("/api/me/cvs", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (client, userId, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
    }

    private static async Task PreviewAsync(HttpClient candidate, Guid cvId, Guid jobId)
    {
        var response = await candidate.PostAsJsonAsync("/api/ai/score-preview", new { cvId, jobId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Han 0 ngay: den han ngay (Worker chan gia tri nay, service thi khong).</summary>
    private async Task RunRetentionAsync(bool dryRun)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<RetentionService>()
            .RunAsync(new RetentionPolicy(RejectedRetentionDays: 0), dryRun);
        Assert.Equal(1, result.Applications);
    }

    private async Task<List<ScoringLogEntry>> LogsAsync(Guid jobId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        return await db.Set<ScoringLogEntry>().AsNoTracking().Where(x => x.JobId == jobId).ToListAsync();
    }
}
