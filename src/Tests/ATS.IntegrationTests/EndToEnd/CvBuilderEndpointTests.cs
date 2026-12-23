using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ATS.AiScreening.Domain.Ports;
using ATS.Recruitment.Domain.Ports;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.EndToEnd;

/// <summary>Tao CV tu form: DOCX sinh ra di qua dung extractor va anonymizer that. Du lieu GIA.</summary>
public sealed class CvBuilderEndpointTests : IClassFixture<E2eApiFactory>
{
    private readonly E2eApiFactory _factory;

    public CvBuilderEndpointTests(E2eApiFactory factory) => _factory = factory;

    private static Dictionary<string, object?> Form() => new()
    {
        ["name"] = "CV Backend",
        ["fullName"] = "Đỗ Thị Thử Nghiệm",
        ["email"] = "thu.nghiem+cv@example.com",
        ["phone"] = "(+84) 912 345 678",
        ["address"] = "Số 12 ngõ 34 đường Thử Nghiệm, phường Mẫu, Hà Nội",
        ["dateOfBirth"] = "2003-04-05",
        ["objective"] = "Trở thành lập trình viên backend.\nHọc thêm Docker.",
        ["education"] = new[] { new { school = "Đại học Mẫu Giả", major = "Công nghệ thông tin", period = "2021 - 2025", description = "" } },
        ["experience"] = new[] { new { company = "Công ty Ví Dụ", position = "Thực tập sinh", period = "06/2024 - 12/2024", description = "Viết API bằng C# và ASP.NET Core.\n2 năm kinh nghiệm PostgreSQL." } },
        ["skills"] = "C#\nPostgreSQL\n\nDocker",
        ["certificates"] = "AWS Cloud Practitioner (2024)",
        ["consentVersion"] = ATS.Recruitment.Domain.ConsentNotice.CvProcessingVersion,
    };

    [Fact]
    public async Task Tao_CV_trich_duoc_chu_an_danh_het_PII_roi_nop_don_va_tai_ve()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Tao CV");
        var (candidate, _, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Tao CV");

        var created = await candidate.PostAsJsonAsync("/api/me/cvs/form", Form());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var cv = await created.Content.ReadFromJsonAsync<JsonElement>();
        var cvId = cv.GetProperty("id").GetGuid();
        Assert.Equal("docx", cv.GetProperty("fileType").GetString());
        Assert.True(cv.GetProperty("hasText").GetBoolean());
        Assert.True(cv.GetProperty("isDefault").GetBoolean());

        var download = await candidate.GetAsync($"/api/me/cvs/{cvId}/file");
        var bytes = await download.Content.ReadAsByteArrayAsync();
        using (var document = WordprocessingDocument.Open(new MemoryStream(bytes), isEditable: false))
        {
            Assert.Empty(new OpenXmlValidator().Validate(document));
        }

        var text = await _factory.Services.GetRequiredService<ICvTextExtractor>().ExtractAsync(new MemoryStream(bytes), "docx");
        string[] pii = ["Đỗ Thị Thử Nghiệm", "thu.nghiem", "example.com", "912 345 678", "ngõ 34", "phường Mẫu", "05/04/2003"];
        Assert.All(pii, value => Assert.Contains(value, text, StringComparison.Ordinal));

        var anonymized = await _factory.Services.GetRequiredService<IAnonymizer>().AnonymizeAsync(text);
        Assert.All(pii, value => Assert.DoesNotContain(value, anonymized.Text, StringComparison.OrdinalIgnoreCase));
        foreach (var expected in new[] { "Họ và tên: [NAME]", "Email: [EMAIL]", "Điện thoại: [PHONE]", "Địa chỉ: [ADDRESS]", "Ngày sinh: [DOB]" })
        {
            Assert.Contains(expected, anonymized.Text, StringComparison.Ordinal);
        }

        // Phan de cham diem phai con nguyen.
        foreach (var kept in new[] { "Kinh nghiệm làm việc", "Viết API bằng C# và ASP.NET Core.", "2 năm kinh nghiệm PostgreSQL.", "Docker", "AWS Cloud Practitioner (2024)" })
        {
            Assert.Contains(kept, anonymized.Text, StringComparison.Ordinal);
        }

        Assert.Contains("C#", anonymized.Skills);

        var job = await hr.PostAsJsonAsync("/api/jobs", new
        {
            title = $"Backend {Guid.NewGuid():N}",
            description = "API",
            requirements = "C#, PostgreSQL",
            location = "Ha Noi",
            employmentType = "FullTime",
            publish = true,
        });
        var jobId = (await job.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var applied = await candidate.PostAsJsonAsync("/api/applications", new { jobId, cvId });
        Assert.Equal(HttpStatusCode.Created, applied.StatusCode);
        Assert.True(await _factory.RunWorkerAsync() >= 1);
        var ranked = await hr.GetFromJsonAsync<JsonElement>($"/api/jobs/{jobId}/applications");
        Assert.Equal("Scored", Assert.Single(ranked.EnumerateArray()).GetProperty("screeningStatus").GetString());

        // Da nop don thi khong xoa duoc — y het CV upload.
        Assert.Equal(HttpStatusCode.Conflict, (await candidate.DeleteAsync($"/api/me/cvs/{cvId}")).StatusCode);
    }

    [Theory]
    [InlineData("name", " ")]
    [InlineData("fullName", "")]
    [InlineData("fullName", "Đỗ Thị\nThử")]
    [InlineData("fullName", "Đỗ Thị\u2028Thử")]
    [InlineData("objective", "a\u0001b")]
    [InlineData("objective", "a\uFFFEb")]
    [InlineData("email", "o'brien@example.com")]
    [InlineData("phone", "+1 202 555 0100")]
    [InlineData("phone", "0912  345 678")]
    [InlineData("dateOfBirth", "2999-01-01")]
    public async Task Truong_sai_thi_400_va_khong_tao_CV(string field, string value)
    {
        var form = Form();
        form[field] = value;

        await AssertRejectedAsync(form);
    }

    [Fact]
    public async Task Qua_dai_qua_so_muc_hoac_muc_rong_thi_400()
    {
        var longName = Form();
        longName["fullName"] = new string('a', 101);
        var manySkills = Form();
        manySkills["skills"] = string.Join('\n', Enumerable.Repeat("C#", 51));
        var manyEducation = Form();
        manyEducation["education"] = Enumerable.Repeat(new { school = "A" }, 11).ToArray();
        var nullItem = Form();
        nullItem["experience"] = new object?[] { null };
        var missingPosition = Form();
        missingPosition["experience"] = new[] { new { company = "A" } };

        foreach (var form in new[] { longName, manySkills, manyEducation, nullItem, missingPosition })
        {
            await AssertRejectedAsync(form);
        }
    }

    [Fact]
    public async Task HR_khong_tao_duoc_CV()
    {
        var (hr, _, _) = await _factory.RegisterAsync("HR", "HR Khong Tao");

        Assert.Equal(HttpStatusCode.Forbidden, (await hr.PostAsJsonAsync("/api/me/cvs/form", Form())).StatusCode);
    }

    private async Task AssertRejectedAsync(Dictionary<string, object?> form)
    {
        var (candidate, _, _) = await _factory.RegisterAsync("Candidate", "Ung Vien Sai");

        var response = await candidate.PostAsJsonAsync("/api/me/cvs/form", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var list = await candidate.GetFromJsonAsync<JsonElement>("/api/me/cvs");
        Assert.Equal(0, list.GetArrayLength());
    }
}
