using ATS.AiScreening.Domain.Industry;
using ATS.AiScreening.Domain.Services;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>
/// ADR-4 — Industry Pack. KHONG goi SkillCatalog.Activate o day: test chay song song, doi pack
/// toan cuc se lam test khac do ngau nhien. Pack khac IT duoc kiem qua <c>new SkillVocabulary(pack)</c>.
/// </summary>
public sealed class IndustryPackTests
{
    /// <summary>Danh sach ky nang IT TRUOC ADR-4 (viet cung trong SkillCatalog.cs), dung thu tu.</summary>
    private static readonly string[] ItSkillsBeforeAdr4 =
    [
        "C#",
        ".NET",
        "ASP.NET Core",
        "Entity Framework",
        "LINQ",
        "Blazor",
        "Java",
        "Spring Boot",
        "Kotlin",
        "Python",
        "Django",
        "Flask",
        "FastAPI",
        "JavaScript",
        "TypeScript",
        "Node.js",
        "React",
        "React Native",
        "Angular",
        "Vue.js",
        "Next.js",
        "HTML",
        "CSS",
        "Tailwind CSS",
        "PHP",
        "Laravel",
        "Go",
        "Rust",
        "Ruby",
        "Swift",
        "Flutter",
        "Android",
        "iOS",
        "SQL",
        "PostgreSQL",
        "MySQL",
        "SQL Server",
        "Oracle",
        "MongoDB",
        "Redis",
        "Elasticsearch",
        "RabbitMQ",
        "Kafka",
        "Docker",
        "Kubernetes",
        "AWS",
        "Azure",
        "GCP",
        "Linux",
        "Git",
        "CI/CD",
        "Terraform",
        "REST API",
        "GraphQL",
        "gRPC",
        "Microservices",
        "Clean Architecture",
        "Unit Testing",
        "Selenium",
        "Machine Learning",
        "Deep Learning",
        "TensorFlow",
        "PyTorch",
        "Pandas",
        "NumPy",
        "Power BI",
        "Tableau",
        "Excel",
        "Figma",
        "Agile",
        "Jira",
        "Tieng Anh",
    ];

    [Fact]
    public void Pack_IT_giu_dung_danh_muc_cu_va_thu_tu_cu()
        => Assert.Equal(ItSkillsBeforeAdr4, IndustryPacks.Load("it").Skills.Select(s => s.Name));

    [Fact]
    public void Mac_dinh_la_pack_IT_va_prompt_IT_khong_co_ngu_canh_them()
    {
        Assert.Equal(IndustryPack.DefaultId, SkillCatalog.ActivePack.Id);
        Assert.Equal(ItSkillsBeforeAdr4, SkillCatalog.KnownSkills);
        Assert.Equal(string.Empty, IndustryPacks.Load("it").PromptContext);
    }

    [Fact]
    public void Go_van_phan_biet_hoa_thuong_sau_khi_chuyen_sang_JSON()
    {
        var it = new SkillVocabulary(IndustryPacks.Load("it"));

        Assert.Contains("Go", it.ExtractKnownSkills("Backend bang Go va Python"));
        Assert.DoesNotContain("Go", it.ExtractKnownSkills("let's go to the office"));
    }

    [Fact]
    public void Co_san_pack_it_va_marketing()
    {
        Assert.Contains("it", IndustryPacks.Available);
        Assert.Contains("marketing", IndustryPacks.Available);
    }

    [Fact]
    public void Pack_khong_ton_tai_bao_loi_ke_ten_pack_co_san()
    {
        var ex = Assert.Throws<ArgumentException>(() => IndustryPacks.Load("ke-toan"));

        Assert.Contains("ke-toan", ex.Message, StringComparison.Ordinal);
        Assert.Contains("marketing", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ten_pack_khong_phan_biet_hoa_thuong_va_khoang_trang()
        => Assert.Equal("marketing", IndustryPacks.Load("  Marketing ").Id);

    [Theory]
    [InlineData("it")]
    [InlineData("marketing")]
    public void Moi_alias_chi_thuoc_mot_ky_nang(string id)
    {
        // Alias trung giua hai ky nang thi Canonicalize tra ve ky nang dung truoc — sai lang lang.
        var trung = IndustryPacks.Load(id).Skills
            .SelectMany(s => s.Aliases.Append(s.Name).Select(a => (Alias: a.ToLowerInvariant(), Skill: s.Name)))
            .Distinct()
            .GroupBy(x => x.Alias)
            .Where(g => g.Select(x => x.Skill).Distinct().Count() > 1)
            .Select(g => g.Key)
            .ToArray();

        Assert.Empty(trung);
    }

    [Fact]
    public void Pack_marketing_trich_ky_nang_marketing_tu_CV_tieng_Viet()
    {
        var marketing = new SkillVocabulary(IndustryPacks.Load("marketing"));
        const string cv = """
            2 nam chay quang cao Facebook va Google Ads cho chuoi my pham, ngan sach 200 trieu/thang.
            Toi uu SEO onpage cho website, do luong bang GA4. Lam viec voi KOL, quan tri fanpage 50k.
            Thiet ke banner bang Canva.
            """;

        var skills = marketing.ExtractKnownSkills(cv);

        Assert.Contains("Google Ads", skills);
        Assert.Contains("SEO", skills);
        Assert.Contains("Google Analytics", skills);
        Assert.Contains("Influencer Marketing", skills);
        Assert.Contains("Social Media", skills);
        Assert.Contains("Canva", skills);
    }

    [Fact]
    public void Pack_marketing_khong_nhan_ky_nang_IT_va_nguoc_lai()
    {
        var marketing = new SkillVocabulary(IndustryPacks.Load("marketing"));
        var it = new SkillVocabulary(IndustryPacks.Load("it"));
        const string cv = "Docker, Kubernetes, C# va Google Ads";

        Assert.Equal(["Google Ads"], marketing.ExtractKnownSkills(cv));
        Assert.DoesNotContain("Google Ads", it.ExtractKnownSkills(cv));
    }

    [Fact]
    public void Pack_marketing_co_ngu_canh_prompt_va_version()
    {
        var pack = IndustryPacks.Load("marketing");

        Assert.False(pack.IsDefault);
        Assert.False(string.IsNullOrWhiteSpace(pack.PromptContext));
        Assert.True(pack.Version >= 1);
    }

    [Fact]
    public void PR_chi_khop_viet_hoa_khong_khop_chu_pr_trong_cau()
    {
        var marketing = new SkillVocabulary(IndustryPacks.Load("marketing"));

        Assert.Contains("PR", marketing.ExtractKnownSkills("Phu trach PR va truyen thong"));
        Assert.DoesNotContain("PR", marketing.ExtractKnownSkills("viet bai pr san pham"));
    }
}
