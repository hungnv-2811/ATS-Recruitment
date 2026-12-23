using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ATS.Persistence;
using ATS.Recruitment.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>Phan quyen HTTP cua theo doi HR va anh tin; UC-12 xoa du lieu theo doi.</summary>
public sealed class HrFollowAndJobImageEndpointTests : IClassFixture<E2eApiFactory>
{
    private const string Password = "Matkhau@123";

    /// <summary>PNG 1x1 giai ma duoc; CRC tinh bang zlib.</summary>
    private static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x02, 0x00, 0x00, 0x00, 0x90, 0x77, 0x53,
        0xDE, 0x00, 0x00, 0x00, 0x0C, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x63, 0x90, 0x8B, 0x3A, 0x01,
        0x00, 0x01, 0xDA, 0x01, 0x41, 0xA2, 0xCE, 0xA8, 0x2A, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E,
        0x44, 0xAE, 0x42, 0x60, 0x82,
    ];

    /// <summary>Cung anh do, them chunk tEXt "Comment: GPS-SECRET" sau IHDR.</summary>
    private static readonly byte[] PngWithMetadata =
    [
        .. Png[..33],
        0x00, 0x00, 0x00, 0x12, 0x74, 0x45, 0x58, 0x74, 0x43, 0x6F, 0x6D, 0x6D, 0x65, 0x6E, 0x74, 0x00,
        0x47, 0x50, 0x53, 0x2D, 0x53, 0x45, 0x43, 0x52, 0x45, 0x54, 0x69, 0x30, 0xA1, 0xFB,
        .. Png[33..],
    ];

    private readonly E2eApiFactory _factory;

    public HrFollowAndJobImageEndpointTests(E2eApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Theo_doi_HR_chi_cho_ung_vien_khong_lo_user_id_email_va_bi_xoa_theo_tai_khoan()
    {
        var (hr, hrUserId, hrEmail) = await _factory.RegisterAsync("HR", "HR Duoc Theo Doi");
        var (candidate, userId, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Theo Doi");
        var anonymous = _factory.CreateClient();
        var jobId = await CreateJobAsync(hr);
        var hrUrl = $"/api/jobs/{jobId}/hr";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(hrUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.GetAsync(hrUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/me/followed-hrs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.GetAsync("/api/me/followed-hrs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.GetAsync("/api/me/followed-hrs/jobs")).StatusCode);

        var info = await candidate.GetFromJsonAsync<JsonElement>(hrUrl);
        Assert.Equal(["fullName", "hrId", "isFollowed"], info.EnumerateObject().Select(p => p.Name).Order());
        var hrId = info.GetProperty("hrId").GetGuid();
        Assert.NotEqual(hrUserId, hrId);
        var follow = $"/api/me/followed-hrs/{hrId}";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsync(follow, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.PutAsync(follow, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.DeleteAsync(follow)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await candidate.PutAsync($"/api/me/followed-hrs/{Guid.NewGuid()}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await candidate.PutAsync(follow, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await candidate.PutAsync(follow, null)).StatusCode);

        foreach (var url in new[] { hrUrl, "/api/me/followed-hrs", "/api/me/followed-hrs/jobs" })
        {
            var body = await candidate.GetStringAsync(url);
            Assert.DoesNotContain(hrUserId.ToString(), body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(hrEmail, body, StringComparison.OrdinalIgnoreCase);
        }

        var jobs = await candidate.GetFromJsonAsync<JsonElement>("/api/me/followed-hrs/jobs");
        var row = Assert.Single(jobs.GetProperty("items").EnumerateArray());
        Assert.Equal(jobId, row.GetProperty("job").GetProperty("id").GetGuid());

        Assert.Equal(1, await CountFollowedAsync(userId));
        var erased = await candidate.PostAsJsonAsync("/api/me/delete", new { password = Password });
        Assert.Equal(HttpStatusCode.OK, erased.StatusCode);
        Assert.Equal(0, await CountFollowedAsync(userId));
    }

    [Fact]
    public async Task Anh_tin_kiem_quyen_kiem_noi_dung_va_khong_cong_khai_sau_khi_dong_tin()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Co Anh");
        var (otherHr, _, _) = await _factory.RegisterAsync("HR", "HR Khac");
        var (applicant, _, _) = await _factory.RegisterAsync("Candidate", "Da Nop");
        var (other, _, _) = await _factory.RegisterAsync("Candidate", "Chua Nop");
        var anonymous = _factory.CreateClient();
        var jobId = await CreateJobAsync(hr);
        var url = $"/api/jobs/{jobId}/image";

        Assert.Equal(HttpStatusCode.Unauthorized, (await PutAsync(anonymous, url, Png)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutAsync(applicant, url, Png)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutAsync(otherHr, url, Png)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherHr.DeleteAsync(url)).StatusCode);

        // File gia: duoi va Content-Type noi la anh, noi dung thi khong.
        Assert.Equal(HttpStatusCode.BadRequest, (await PutAsync(hr, url, "<html></html>"u8.ToArray())).StatusCode);
        var tooBig = new byte[JobImage.MaxBytes + 1];
        Png.CopyTo(tooBig, 0);
        Assert.Equal(HttpStatusCode.BadRequest, (await PutAsync(hr, url, tooBig)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(url)).StatusCode);

        // Ten file va Content-Type cua client bi bo qua: kieu tra ve theo noi dung.
        // File hong cau truc (cat cut) bi tu choi.
        Assert.Equal(HttpStatusCode.BadRequest, (await PutAsync(hr, url, Png[..^5])).StatusCode);
        // Metadata bi bo: tai ve dung bang anh khong co chunk tEXt.
        Assert.Equal(HttpStatusCode.NoContent, (await PutAsync(hr, url, PngWithMetadata, "../../evil.exe", "text/html")).StatusCode);
        var shown = await anonymous.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, shown.StatusCode);
        Assert.Equal("image/png", shown.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(shown.Headers.GetValues("X-Content-Type-Options")));
        Assert.True(shown.Headers.CacheControl is { NoCache: true, Private: true });
        Assert.Equal(Png, await shown.Content.ReadAsByteArrayAsync());
        var etag = shown.Headers.ETag!;
        Assert.Equal(HttpStatusCode.NotModified, (await ConditionalGetAsync(anonymous, url, etag)).StatusCode);

        var docx = DocxBuilder.Build("Backend developer C#");
        using var form = DocxBuilder.UploadForm(docx, "CV");
        var cv = await (await applicant.PostAsync("/api/me/cvs", form)).Content.ReadFromJsonAsync<JsonElement>();
        var apply = await applicant.PostAsJsonAsync("/api/applications", new { jobId, cvId = cv.GetProperty("id").GetGuid() });
        Assert.Equal(HttpStatusCode.Created, apply.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await hr.PostAsync($"/api/jobs/{jobId}/close", null)).StatusCode);

        // ETag cu khong duoc mo lai anh: kiem quyen truoc, cache sau.
        Assert.Equal(HttpStatusCode.NotFound, (await ConditionalGetAsync(anonymous, url, etag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherHr.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await applicant.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await hr.GetAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await hr.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await hr.GetAsync(url)).StatusCode);
    }

    private static async Task<HttpResponseMessage> PutAsync(
        HttpClient client, string url, byte[] content, string fileName = "anh.png", string contentType = "image/png")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await client.PutAsync(url, form);
    }

    private static async Task<HttpResponseMessage> ConditionalGetAsync(HttpClient client, string url, EntityTagHeaderValue etag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.IfNoneMatch.Add(etag);
        return await client.SendAsync(request);
    }

    private async Task<int> CountFollowedAsync(Guid userId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        var candidate = await db.Set<Candidate>().SingleAsync(c => c.UserId == userId);
        return await db.Set<FollowedHr>().CountAsync(f => f.CandidateId == candidate.Id);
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
