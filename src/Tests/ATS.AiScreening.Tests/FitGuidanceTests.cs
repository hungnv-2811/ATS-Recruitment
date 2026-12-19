using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain.Services;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>FR-AI-01: huong dan doc diem — nguong khuyen nghi va canh bao nhoi tu khoa.</summary>
public sealed class FitGuidanceTests
{
    private const string NormalCv = """
        Sinh vien nam cuoi nganh Cong nghe thong tin.
        Du an tot nghiep: xay dung he thong quan ly thu vien bang C# va ASP.NET Core Web API,
        du lieu luu tren PostgreSQL, trien khai bang Docker Compose tren may ao Ubuntu.
        Thuc tap 3 thang tai mot cong ty phan mem: viet unit test bang xUnit, sua loi giao dien,
        tham gia hop Scrum hang ngay, review code qua pull request tren GitHub.
        Ky nang mem: lam viec nhom, trinh bay bao cao, doc tai lieu tieng Anh chuyen nganh.
        Muc tieu: tro thanh lap trinh vien backend, hoc them ve kien truc phan mem va cloud.
        """;

    [Theory]
    [InlineData(100, FitLevels.Strong)]
    [InlineData(75, FitLevels.Strong)]
    [InlineData(74, FitLevels.Partial)]
    [InlineData(50, FitLevels.Partial)]
    [InlineData(49, FitLevels.Low)]
    [InlineData(0, FitLevels.Low)]
    public async Task Muc_khuyen_nghi_theo_nguong(int score, string expected)
    {
        var cv = await Cv.AnonAsync(NormalCv);

        var guidance = FitGuidance.Evaluate(score, cv, Cv.Jd());

        Assert.Equal(expected, guidance.Level);
        Assert.Equal(FitGuidance.RecommendThreshold, guidance.RecommendThreshold);
    }

    [Fact]
    public async Task CV_binh_thuong_khong_bi_nghi_nhoi_tu_khoa()
    {
        var cv = await Cv.AnonAsync(NormalCv);

        var guidance = FitGuidance.Evaluate(90, cv, Cv.Jd(required: ["C#", "PostgreSQL", "Docker"]));

        Assert.False(guidance.KeywordStuffingSuspected);
        Assert.Empty(guidance.RepeatedSkills);
    }

    [Fact]
    public async Task Mot_ky_nang_lap_qua_nhieu_lan_thi_canh_bao_va_neu_ten()
    {
        var stuffed = NormalCv + "\nDocker Docker Docker Docker Docker Docker Docker";
        var cv = await Cv.AnonAsync(stuffed);

        var guidance = FitGuidance.Evaluate(97, cv, Cv.Jd(required: ["C#", "PostgreSQL", "Docker"]));

        Assert.True(guidance.KeywordStuffingSuspected);
        Assert.Equal(["Docker"], guidance.RepeatedSkills);
    }

    [Fact]
    public async Task Ti_le_tu_khoa_qua_cao_thi_canh_bao_du_khong_ky_nang_nao_vuot_nguong_lap()
    {
        // Moi ky nang chi 5 lan (duoi RepeatLimit) nhung CV gan nhu chi toan tu khoa.
        var filler = string.Join(' ', Enumerable.Repeat("du an", 35));
        var keywords = string.Join(' ', Enumerable.Repeat("C# PostgreSQL Docker", 5));
        var cv = await Cv.AnonAsync($"Lap trinh vien. {keywords} {filler}");

        var guidance = FitGuidance.Evaluate(95, cv, Cv.Jd(required: ["C#", "PostgreSQL", "Docker"]));

        Assert.True(guidance.KeywordStuffingSuspected);
        Assert.Empty(guidance.RepeatedSkills);
    }

    [Fact]
    public async Task CV_ngan_khong_xet_ti_le()
    {
        // 3 tu deu la ky nang = 100% nhung qua ngan de ket luan.
        var cv = await Cv.AnonAsync("C# PostgreSQL Docker");

        var guidance = FitGuidance.Evaluate(90, cv, Cv.Jd(required: ["C#", "PostgreSQL", "Docker"]));

        Assert.False(guidance.KeywordStuffingSuspected);
    }

    [Fact]
    public async Task Ky_nang_uu_tien_cung_duoc_xet_lap()
    {
        var cv = await Cv.AnonAsync(NormalCv + "\nRedis Redis Redis Redis Redis Redis");

        var guidance = FitGuidance.Evaluate(80, cv, Cv.Jd(required: ["C#"], nice: ["Redis"]));

        Assert.Equal(["Redis"], guidance.RepeatedSkills);
    }

    [Fact]
    public async Task Diem_thap_van_canh_bao_nhoi_tu_khoa()
    {
        // Canh bao doc lap voi diem: nhoi ma van thap thi cang can biet.
        var cv = await Cv.AnonAsync(NormalCv + "\nDocker Docker Docker Docker Docker Docker");

        var guidance = FitGuidance.Evaluate(30, cv, Cv.Jd(required: ["Docker"]));

        Assert.Equal(FitLevels.Low, guidance.Level);
        Assert.True(guidance.KeywordStuffingSuspected);
    }
}

public sealed class SkillCatalogCountTests
{
    [Fact]
    public void Dem_nguyen_tu_khong_dem_Java_trong_JavaScript()
        => Assert.Equal(1, SkillCatalog.CountMentions("Java, JavaScript, JavaScript", "Java"));

    [Fact]
    public void Ten_goi_khac_duoc_cong_vao()
        => Assert.Equal(3, SkillCatalog.CountMentions("Postgres, PostgreSQL va postgres", "PostgreSQL"));

    [Theory]
    [InlineData("Node.js", "Node.js")]
    [InlineData("ASP.NET Core", "ASP.NET Core")]
    [InlineData("REST API", "REST API")]
    public void Alias_long_nhau_chi_dem_mot_lan(string text, string skill)
        => Assert.Equal(1, SkillCatalog.CountMentions(text, skill));

    [Fact]
    public void Ky_nang_ngoai_danh_muc_dem_theo_chu()
        => Assert.Equal(2, SkillCatalog.CountMentions("Figma va figma", "Figma"));

    [Fact]
    public void Ky_nang_tu_do_khong_co_trong_danh_muc()
        => Assert.Equal(2, SkillCatalog.CountMentions("SEO onpage, SEO offpage", "SEO"));

    [Fact]
    public void Khong_xuat_hien_thi_0()
        => Assert.Equal(0, SkillCatalog.CountMentions("Python", "Docker"));
}

public sealed class FitGuidanceContractTests
{
    [Fact]
    public void Gia_tri_Level_khop_voi_tai_lieu_contract()
    {
        // docs/contracts.md muc 8.3 va UI (JobDetail.razor) dua vao dung 3 chuoi nay.
        Assert.Equal("Strong", FitLevels.Strong);
        Assert.Equal("Partial", FitLevels.Partial);
        Assert.Equal("Low", FitLevels.Low);
        Assert.Equal(75, FitGuidance.RecommendThreshold);
        Assert.NotNull(typeof(ScorePreviewResponse).GetProperty(nameof(ScorePreviewResponse.Guidance)));
    }
}
