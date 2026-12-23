using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>FR-23 / FR-21 qua HTTP that: ep dong y o server va quyen tren endpoint moi.</summary>
public sealed class ConsentEndpointTests : IClassFixture<E2eApiFactory>
{
    private readonly E2eApiFactory _factory;

    public ConsentEndpointTests(E2eApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Tai_len_khong_co_dong_y_tra_400()
    {
        var (candidate, _, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Khong Tich");
        using var form = DocxBuilder.UploadForm(DocxBuilder.Build("C#"), "CV");
        using var withoutConsent = new MultipartFormDataContent();
        foreach (var part in form.Where(p => p.Headers.ContentDisposition!.Name!.Trim('"') != "consentVersion"))
        {
            withoutConsent.Add(part);
        }

        var response = await candidate.PostAsync("/api/me/cvs", withoutConsent);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("[]", await candidate.GetStringAsync("/api/me/cvs"));
    }

    [Fact]
    public async Task Endpoint_dong_y_va_rut_dong_y_chi_danh_cho_ung_vien()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Thu Dong Y");
        var (candidate, _, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Thu Dong Y");
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Forbidden, (await hr.DeleteAsync($"/api/applications/{id}/keep-consent")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await candidate.DeleteAsync($"/api/applications/{id}/keep-consent")).StatusCode);
        var consent = await candidate.PostAsJsonAsync(
            $"/api/me/cvs/{id}/consent", new { consentVersion = ATS.Recruitment.Domain.ConsentNotice.CvProcessingVersion });
        Assert.Equal(HttpStatusCode.NotFound, consent.StatusCode);
    }
}
