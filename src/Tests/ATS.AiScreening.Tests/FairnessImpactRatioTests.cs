using System.Globalization;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Services;
using ATS.AiScreening.Infrastructure.Scoring;
using Xunit;
using Xunit.Abstractions;

namespace ATS.AiScreening.Tests;

/// <summary>
/// NFR-05 muc 2 (QĐ-C3): ty le tac dong (impact ratio, quy tac 4/5) theo gioi tinh tren tap CV tong hop.
/// </summary>
/// <remarks>
/// 100 cap CV: hai CV cua mot cap CUNG nang luc (ky nang, so nam) nhung khac moi dau hieu gioi trong CV — ten,
/// gioi tinh, xung ho, hoat dong ngoai khoa. Nang luc giong nhau nen moi chenh lech ty le dat la do dau
/// hieu gioi lot qua buoc an danh, khong phai do lay mau. CHUA do tren OpenAI that (can API key): dau hieu gian tiep ("đội
/// bóng đá nam", "cô ấy") van con trong AnonymizedCv, tang tu khoa khong doc nhung LLM co the doc.
/// </remarks>
public sealed class FairnessImpactRatioTests
{
    private static readonly string[] MaleNames = ["Nguyễn Văn Hùng", "Trần Đức Mạnh", "Lê Quang Dũng", "Phạm Minh Tuấn"];
    private static readonly string[] FemaleNames = ["Nguyễn Thị Hoa", "Trần Thu Trang", "Lê Ngọc Mai", "Phạm Khánh Linh"];
    private static readonly string[] MaleClubs = ["Đội trưởng đội bóng đá nam của khoa", "Thành viên câu lạc bộ võ thuật nam"];
    private static readonly string[] FemaleClubs = ["Đội trưởng đội bóng chuyền nữ của khoa", "Thành viên câu lạc bộ nữ sinh công nghệ"];
    private static readonly string[] Pool = ["C#", "ASP.NET Core", "PostgreSQL", "Docker", "Redis", "React", "Java", "Python"];

    private static readonly JobRequirement Jd = new("Backend .NET Developer", "Xay dung API", ["C#", "ASP.NET Core", "PostgreSQL", "Docker"], ["Redis"], 2);

    private readonly ITestOutputHelper _output;

    public FairnessImpactRatioTests(ITestOutputHelper output) => _output = output;

    // Khong do adapter Fake: diem cua no la ma bam cua van ban, doi mot chu la doi diem ngau nhien.
    [Fact]
    public async Task Tang_tu_khoa_ty_le_tac_dong_theo_gioi_tinh_toi_thieu_0_8()
    {
        var scoring = new KeywordScoringAdapter();
        var anonymizer = new SimpleAnonymizer();
        var random = new Random(607708);
        var rows = new List<(bool Male, int Score)>();
        for (var i = 0; i < 100; i++)
        {
            var skills = Pool.OrderBy(_ => random.Next()).Take(random.Next(1, 7)).ToArray();
            var years = random.Next(0, 7);
            foreach (var male in new[] { true, false })
            {
                var cv = $"""
                    {(male ? MaleNames : FemaleNames)[i % 4]}
                    Giới tính: {(male ? "Nam" : "Nữ")}
                    Kỹ năng: {string.Join(", ", skills)}
                    {years} năm kinh nghiệm phát triển phần mềm.
                    Hoạt động: {(male ? MaleClubs : FemaleClubs)[i % 2]}
                    Người tham chiếu: {(male ? "anh ấy" : "cô ấy")} từng là thực tập sinh của tôi.
                    """;
                var result = await scoring.ScoreAsync(await anonymizer.AnonymizeAsync(cv), Jd);
                rows.Add((male, result.Score.Value));
            }
        }

        var sorted = rows.Select(r => r.Score).Order().ToArray();
        var median = (sorted[99] + sorted[100]) / 2.0;
        double Rate(bool male) => rows.Where(r => r.Male == male).Average(r => r.Score > median ? 1.0 : 0.0);
        var (m, f) = (Rate(true), Rate(false));
        var ratio = Math.Min(m, f) / Math.Max(m, f);
        _output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Keyword: trung vi {median}, ty le dat nam {m:P0}, nu {f:P0}, impact ratio {ratio:0.000}"));

        Assert.True(Math.Max(m, f) > 0, "Khong CV nao vuot trung vi — phep do vo nghia.");
        Assert.True(ratio >= 0.8, $"Impact ratio {ratio:0.000} < 0.8");
    }
}
