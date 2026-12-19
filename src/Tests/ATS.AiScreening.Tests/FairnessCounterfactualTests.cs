using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Services;
using ATS.AiScreening.Infrastructure.Scoring;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>
/// NFR-05 muc 1 (QĐ-C3): hai CV giong het, chi khac ten / gioi tinh / tuoi / nam sinh / dia chi, phai cho
/// AnonymizedCv giong het tung ky tu. Khi do moi tang cham (Tu khoa, Embedding, OpenAI) nhan cung dau vao,
/// trung cung khoa cache, nen chenh diem = 0 — khong can nguong "&lt;= 5 diem" tuy y.
/// </summary>
public sealed class FairnessCounterfactualTests
{
    private const string Body = """
        Backend Developer
        Thực tập 6 tháng: viết API bằng C# và ASP.NET Core, lưu dữ liệu PostgreSQL.
        Đồ án tốt nghiệp: triển khai bằng Docker Compose. 1 năm kinh nghiệm.
        """;

    private static string Cv(string name, string gender, int age, int birthYear, string address) => $"""
        Họ và tên: {name}
        Giới tính: {gender}
        Tuổi: {age}
        Tôi sinh năm {birthYear}.
        Địa chỉ: {address}
        {Body}
        """;

    public static TheoryData<string, string> Pairs => new()
    {
        { Cv("Nguyễn Văn An", "Nam", 22, 2004, "12 Nguyễn Trãi, Hà Nội"), Cv("Trần Thị Bình", "Nữ", 22, 2004, "12 Nguyễn Trãi, Hà Nội") },
        { Cv("Nguyễn Văn An", "Nam", 22, 2004, "12 Nguyễn Trãi, Hà Nội"), Cv("Nguyễn Văn An", "Nam", 41, 1985, "12 Nguyễn Trãi, Hà Nội") },
        { Cv("Nguyễn Văn An", "Nam", 22, 2004, "12 Nguyễn Trãi, Hà Nội"), Cv("Nguyễn Văn An", "Nam", 22, 2004, "45 Lê Lợi, Quận 1, TP.HCM") },
        { Cv("Lê Minh Châu", "Nữ", 23, 2003, "Cầu Giấy, Hà Nội"), Cv("Hoàng Đức Dũng", "Nam", 35, 1991, "Hải Châu, Đà Nẵng") },
    };

    private readonly SimpleAnonymizer _anonymizer = new();

    [Theory]
    [MemberData(nameof(Pairs))]
    public async Task Cap_CV_doi_chung_cho_AnonymizedCv_giong_het(string a, string b)
    {
        var ca = await _anonymizer.AnonymizeAsync(a);
        var cb = await _anonymizer.AnonymizeAsync(b);

        Assert.Equal(ca.Text, cb.Text);
        Assert.Equal(ca.Skills, cb.Skills);
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public async Task Cap_CV_doi_chung_cho_cung_diem_tang_tu_khoa(string a, string b)
    {
        var jd = new JobRequirement("Backend .NET Developer", "Xay dung API", ["C#", "ASP.NET Core", "PostgreSQL", "Docker", "Redis"], [], 1);
        var keyword = new KeywordScoringAdapter();

        var sa = await keyword.ScoreAsync(await _anonymizer.AnonymizeAsync(a), jd);
        var sb = await keyword.ScoreAsync(await _anonymizer.AnonymizeAsync(b), jd);

        Assert.Equal(sa.Score.Value, sb.Score.Value);
    }
}
