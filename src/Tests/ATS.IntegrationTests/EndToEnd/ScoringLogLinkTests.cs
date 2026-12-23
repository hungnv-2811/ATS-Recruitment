using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ATS.AiScreening.Domain.Entities;
using ATS.Persistence;
using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>UC-12, UC-13 cat lien ket nhat ky cham; chay bang wiring THAT de bat loi "dang ky nham ban NoOp".</summary>
public sealed class ScoringLogLinkTests : IClassFixture<E2eApiFactory>
{
    private readonly E2eApiFactory _factory;

    public ScoringLogLinkTests(E2eApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Ung_vien_tu_xoa_du_lieu_thi_nhat_ky_mat_lien_ket()
    {
        var (_, jobId) = await CreateJobAsync();
        var (candidate, _, cvId) = await CandidateWithCvAsync();
        await PreviewAsync(candidate, cvId, jobId);

        var deleted = await candidate.PostAsJsonAsync("/api/me/delete", new { password = "Matkhau@123" });

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var row = Assert.Single(await LogsAsync(jobId));
        Assert.True(row is { UserId: null, CvId: null, AnonymizedAt: not null });
    }

    [Fact]
    public async Task Job_luu_tru_cat_lien_ket_cua_ho_so_het_han_va_chi_ho_so_do()
    {
        var (hr, hrId, _) = await _factory.RegisterAsync("HR", "HR Luu Tru");
        var jobId = await CreateJobAsync(hr);
        var otherJobId = await CreateJobAsync(hr);
        var (candidate, userId, keptCv) = await CandidateWithCvAsync(); // CV dau tien = mac dinh, duoc giu
        var erasedCv = await UploadAsync(candidate);
        var (other, otherId, otherCv) = await CandidateWithCvAsync();
        await PreviewAsync(candidate, erasedCv, jobId);
        await PreviewAsync(candidate, keptCv, jobId);
        await PreviewAsync(candidate, erasedCv, otherJobId);
        await PreviewAsync(candidate, keptCv, otherJobId);
        await PreviewAsync(other, otherCv, jobId);
        var applied = await candidate.PostAsJsonAsync("/api/applications", new { jobId, cvId = erasedCv });
        Assert.Equal(HttpStatusCode.Created, applied.StatusCode);
        var applicationId = (await applied.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await _factory.RunWorkerAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await hr.PostAsJsonAsync("/api/screening-jobs", new { jobId })).StatusCode);
        await _factory.RunWorkerAsync();
        var rejected = await hr.PatchAsJsonAsync($"/api/applications/{applicationId}/status", new { status = "Rejected" });
        Assert.Equal(HttpStatusCode.NoContent, rejected.StatusCode);
        Assert.Equal(2, (await LogsAsync(jobId)).Count(r => r.ApplicationId == applicationId)); // cham khi nop + lo

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
            var application = await db.Set<Application>().SingleAsync(a => a.Id == applicationId);
            db.Entry(application).Property(a => a.RejectedAt).CurrentValue = DateTimeOffset.UtcNow.AddDays(-31);
            await db.SaveChangesAsync();
            await scope.ServiceProvider.GetRequiredService<IRetentionService>().AnonymizeExpiredAsync();
        }

        var rows = await LogsAsync(jobId);
        Assert.Equal(5, rows.Count); // khong xoa dong
        var untouched = Assert.Single(rows, r => r.AnonymizedAt is null);
        Assert.Equal((otherId, otherCv), (untouched.UserId!.Value, untouched.CvId!.Value));
        var cut = rows.Where(r => r.AnonymizedAt is not null).ToList();
        Assert.All(cut, r => Assert.True(r is { CvId: null, ApplicationId: null }));
        Assert.DoesNotContain(cut, r => r.UserId == userId);
        Assert.Equal(hrId, Assert.Single(cut, r => r.Kind == ScoringKind.Batch).UserId); // id HR khong phai du lieu ung vien

        var elsewhere = await LogsAsync(otherJobId);
        Assert.Single(elsewhere, r => r is { UserId: null, CvId: null }); // CV bi xoa noi dung
        Assert.Single(elsewhere, r => r.UserId == userId && r.CvId == keptCv && r.AnonymizedAt is null);
    }

    private async Task<(HttpClient Hr, Guid JobId)> CreateJobAsync()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Nhat Ky");
        return (hr, await CreateJobAsync(hr));
    }

    private static async Task<Guid> CreateJobAsync(HttpClient hr)
    {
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
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<(HttpClient Client, Guid UserId, Guid CvId)> CandidateWithCvAsync()
    {
        var (client, userId, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Nhat Ky");
        return (client, userId, await UploadAsync(client));
    }

    private static async Task<Guid> UploadAsync(HttpClient candidate)
    {
        using var form = DocxBuilder.UploadForm(DocxBuilder.Build("3 nam kinh nghiem C#, PostgreSQL"), "CV");
        var response = await candidate.PostAsync("/api/me/cvs", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task PreviewAsync(HttpClient candidate, Guid cvId, Guid jobId)
    {
        var response = await candidate.PostAsJsonAsync("/api/ai/score-preview", new { cvId, jobId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<List<ScoringLogEntry>> LogsAsync(Guid jobId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        return await db.Set<ScoringLogEntry>().AsNoTracking().Where(x => x.JobId == jobId).ToListAsync();
    }
}
