using ATS.AiScreening.Domain.Services;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>
/// NFR-04 (QĐ-C3): bo mau hoi quy tu thi nghiem TN-AI1 (docs/kiem-chung). Moi dong la mot dang du lieu
/// ca nhan sinh vien VN hay viet. Mau o day la "tap phat trien"; tap kiem tra giu rieng (>= 200 mau) chua co.
/// </summary>
public sealed class AnonymizerRegressionTests
{
    private const string TechTail = "\nKỹ năng: C#, ASP.NET Core, PostgreSQL, Docker, Node.js\n2 năm kinh nghiệm. 2021 - 2025";

    private readonly SimpleAnonymizer _anonymizer = new();

    public static TheoryData<string, string, string> FormattedIdentifiers => new()
    {
        // nhom, dong trong CV, chuoi PII phai bien mat
        { "email", "Email: an.nguyen2003@gmail.com", "an.nguyen2003@gmail.com" },
        { "email", "Liên hệ: binhtt [at] gmail [dot] com", "binhtt" },
        { "sdt", "SĐT: 0912 345 678", "0912 345 678" },
        { "sdt", "Phone: +84 987 654 321", "987 654 321" },
        { "sdt", "Zalo 098.7654.321", "098.7654.321" },
        { "cccd", "CCCD: 001203012345", "001203012345" },
        { "cccd", "Số CMND 012345678", "012345678" },
        { "link", "GitHub: https://github.com/annv2003", "annv2003" },
        { "link", "Portfolio: https://annguyen.dev", "annguyen.dev" },
    };

    public static TheoryData<string, string, string> SensitiveAttributes => new()
    {
        { "ngay-sinh", "Ngày sinh: 12/03/2003", "12/03/2003" },
        { "nam-sinh", "Tôi sinh năm 2003, đang học năm cuối.", "2003" },
        { "tuoi", "Tuổi: 22 tuổi", "22" },
        { "tuoi", "Hiện 22 tuổi, độc thân.", "22 tuổi" },
        { "gioi-tinh", "Giới tính: Nữ", "Nữ" },
    };

    public static TheoryData<string, string, string> NamesAndAddresses => new()
    {
        { "ten", "Họ và tên: Nguyễn Văn An", "Nguyễn Văn An" },
        { "ten", "Xin chào, tôi là Lê Minh Châu, sinh viên năm cuối.", "Lê Minh Châu" },
        { "ten", "Người tham chiếu: anh Phạm Quốc Dũng (Team Lead)", "Phạm Quốc Dũng" },
        { "ten", "Làm việc cùng chị Trần Thị Lan trong dự án.", "Trần Thị Lan" },
        { "dia-chi", "Địa chỉ: 123 đường Nguyễn Trãi, Thanh Xuân", "Nguyễn Trãi" },
        { "dia-chi", "Hiện ở Phường Dịch Vọng, Cầu Giấy, Hà Nội", "Dịch Vọng" },
    };

    [Theory]
    [MemberData(nameof(FormattedIdentifiers))]
    [MemberData(nameof(SensitiveAttributes))]
    [MemberData(nameof(NamesAndAddresses))]
    public async Task Chan_du_lieu_ca_nhan_trong_bo_mau(string group, string line, string pii)
    {
        var result = await _anonymizer.AnonymizeAsync("Backend Developer\n" + line + TechTail);

        Assert.False(result.Text.Contains(pii, StringComparison.OrdinalIgnoreCase), $"[{group}] lot: {pii}");
    }

    [Theory]
    [InlineData("C#")]
    [InlineData("ASP.NET Core")]
    [InlineData("PostgreSQL")]
    [InlineData("Node.js")]
    [InlineData("2 năm kinh nghiệm")]
    [InlineData("2021 - 2025")]
    public async Task Khong_xoa_nham_thong_tin_ky_thuat(string keep)
    {
        var result = await _anonymizer.AnonymizeAsync("Backend Developer" + TechTail + "\nTôi là Backend Developer, làm việc với anh Team Lead.");

        Assert.Contains(keep, result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Chuc_danh_sau_toi_la_khong_bi_coi_la_ten()
    {
        var result = await _anonymizer.AnonymizeAsync("Tôi là Backend Developer có 2 năm kinh nghiệm C#.");

        Assert.Contains("Backend Developer", result.Text, StringComparison.Ordinal);
    }
}
