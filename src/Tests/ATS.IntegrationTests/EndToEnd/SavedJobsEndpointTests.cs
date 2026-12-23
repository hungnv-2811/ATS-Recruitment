using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ATS.Persistence;
using ATS.Recruitment.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>Phan quyen HTTP cua tin da luu, viec lam lien quan, file CV cua ung vien; UC-12 xoa tin da luu.</summary>
public sealed class SavedJobsEndpointTests : IClassFixture<E2eApiFactory>
{
    private const string Password = "Matkhau@123";

    private readonly E2eApiFactory _factory;

    public SavedJobsEndpointTests(E2eApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Chi_ung_vien_dung_duoc_tin_da_luu_va_xoa_tai_khoan_xoa_luon_tin_da_luu()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Luu Tin");
        var (candidate, userId, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Luu Tin");
        var anonymous = _factory.CreateClient();
        var jobId = await CreateJobAsync(hr);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/me/saved-jobs")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsync($"/api/me/saved-jobs/{jobId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.GetAsync("/api/me/saved-jobs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.PutAsync($"/api/me/saved-jobs/{jobId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.DeleteAsync($"/api/me/saved-jobs/{jobId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await candidate.PutAsync($"/api/me/saved-jobs/{jobId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await candidate.PutAsync($"/api/me/saved-jobs/{jobId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await candidate.PutAsync($"/api/me/saved-jobs/{Guid.NewGuid()}", null)).StatusCode);
        var list = await candidate.GetFromJsonAsync<JsonElement>("/api/me/saved-jobs");
        var row = Assert.Single(list.EnumerateArray());
        Assert.Equal(jobId, row.GetProperty("jobId").GetGuid());
        Assert.False(row.TryGetProperty("description", out _), "Danh sach da luu khong duoc tra noi dung tin.");

        Assert.Equal(HttpStatusCode.NoContent, (await candidate.DeleteAsync($"/api/me/saved-jobs/{jobId}")).StatusCode);
        Assert.Equal(0, (await candidate.GetFromJsonAsync<JsonElement>("/api/me/saved-jobs")).GetArrayLength());

        // UC-12: con tin da luu luc xoa tai khoan.
        await candidate.PutAsync($"/api/me/saved-jobs/{jobId}", null);
        Assert.Equal(1, await CountSavedAsync(userId));
        var erased = await candidate.PostAsJsonAsync("/api/me/delete", new { password = Password });
        Assert.Equal(HttpStatusCode.OK, erased.StatusCode);
        Assert.Equal(0, await CountSavedAsync(userId));
    }

    [Fact]
    public async Task Lien_quan_cho_an_danh_va_tai_CV_chi_cho_chinh_chu()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Lien Quan");
        var (owner, _, _) = await _factory.RegisterAsync("Candidate", "Chu CV");
        var (other, _, _) = await _factory.RegisterAsync("Candidate", "Nguoi Khac");
        var anonymous = _factory.CreateClient();
        var jobId = await CreateJobAsync(hr);
        var secondId = await CreateJobAsync(hr);

        var related = await anonymous.GetFromJsonAsync<JsonElement>($"/api/jobs/{jobId}/related?take=20");
        var ids = related.EnumerateArray().Select(j => j.GetProperty("id").GetGuid()).ToList();
        Assert.Contains(secondId, ids);
        Assert.DoesNotContain(jobId, ids);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/api/jobs/{Guid.NewGuid()}/related")).StatusCode);

        var docx = DocxBuilder.Build("Backend developer C#");
        using var form = DocxBuilder.UploadForm(docx, "CV rieng");
        var uploaded = await (await owner.PostAsync("/api/me/cvs", form)).Content.ReadFromJsonAsync<JsonElement>();
        var url = $"/api/me/cvs/{uploaded.GetProperty("id").GetGuid()}/file";

        var mine = await owner.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        Assert.Equal(docx, await mine.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(url)).StatusCode);
    }

    private async Task<int> CountSavedAsync(Guid userId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        var candidate = await db.Set<Candidate>().SingleAsync(c => c.UserId == userId);
        return await db.Set<SavedJob>().CountAsync(s => s.CandidateId == candidate.Id);
    }

    private static async Task<Guid> CreateJobAsync(HttpClient hr)
    {
        var response = await hr.PostAsJsonAsync("/api/jobs", new
        {
            title = "Backend .NET",
            description = "Mo ta",
            requirements = "C#, PostgreSQL",
            location = "Ha Noi",
            employmentType = "FullTime",
            publish = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
