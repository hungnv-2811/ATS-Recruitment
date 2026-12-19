using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>UC-12 qua HTTP that: POST /api/me/delete — xac nhan mat khau, thu hoi phien, chan HR.</summary>
public sealed class AccountErasureEndpointTests : IClassFixture<E2eApiFactory>
{
    private const string Password = "Matkhau@123";

    private readonly E2eApiFactory _factory;

    public AccountErasureEndpointTests(E2eApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Sai_mat_khau_tra_400_va_phien_van_con()
    {
        var (client, _, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Nham Tay");

        var response = await client.PostAsJsonAsync("/api/me/delete", new { password = "khong-dung" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task Xoa_thanh_cong_thi_token_dang_dung_bi_401_va_khong_dang_nhap_lai_duoc()
    {
        var (client, _, email) = await _factory.RegisterAsync("Candidate", "Ung Vien Xoa Tai Khoan");

        var response = await client.PostAsJsonAsync("/api/me/delete", new { password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetProperty("cvCount").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);

        var login = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.NotEqual(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task HR_goi_endpoint_xoa_bi_403()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Thu Xoa");

        var response = await hr.PostAsJsonAsync("/api/me/delete", new { password = Password });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
