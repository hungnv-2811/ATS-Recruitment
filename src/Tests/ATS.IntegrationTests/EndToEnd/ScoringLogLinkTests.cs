using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ATS.AiScreening.Domain.Entities;
using ATS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>UC-12 cat lien ket nhat ky cham; chay bang wiring THAT de bat loi "dang ky nham ban NoOp".</summary>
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

    private async Task<List<ScoringLogEntry>> LogsAsync(Guid jobId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        return await db.Set<ScoringLogEntry>().AsNoTracking().Where(x => x.JobId == jobId).ToListAsync();
    }
}
