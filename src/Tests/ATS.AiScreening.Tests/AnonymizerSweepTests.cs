using System.Text;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Services;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>PII viet lai trong o tu do, so quoc te, va nhung thu KHONG duoc che nham. Du lieu gia.</summary>
public sealed class AnonymizerSweepTests
{
    private const string Header = "Họ và tên: Đỗ Thị Thử Nghiệm\nĐịa chỉ: Số 12 ngõ 34 đường Hoa Mai, phường Mẫu, Hà Nội\nNgày sinh: 05/04/2003\n";

    private readonly SimpleAnonymizer _anonymizer = new();

    [Theory]
    [InlineData("Đỗ Thị Thử Nghiệm là người chăm chỉ.")]
    [InlineData("do thi thu nghiem")]
    [InlineData("DO THI THU NGHIEM")]
    [InlineData("đỗ thị thử nghiệm")]
    [InlineData("Thử Nghiệm Đỗ Thị")]
    [InlineData("Nghiem Do Thi Thu")]
    [InlineData("Người viết: Đỗ Nghiệm")]
    [InlineData("Ký tên Thu Nghiem")]
    [InlineData("tài khoản dothithunghiem")]
    [InlineData("thư mục do_thi_thu_nghiem")]
    [InlineData("Đỗ  Thị\nThử Nghiệm")]
    public async Task Go_ten_viet_lai_o_moi_dang(string later)
    {
        var result = await _anonymizer.AnonymizeAsync(Header + "Mục tiêu: học hỏi.\n" + later);

        var tail = result.Text[result.Text.IndexOf("Mục tiêu", StringComparison.Ordinal)..];
        Assert.Contains("[NAME]", tail, StringComparison.Ordinal);
        Assert.DoesNotContain("nghiem", RemoveMarks(tail), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Nhà ở số 12 ngõ 34 đường Hoa Mai, gần công ty.", "hoa mai")]
    [InlineData("so 12 ngo 34 duong hoa mai", "hoa mai")]
    [InlineData("Dự án khảo sát khu vực Hoa Mai.", "hoa mai")]
    [InlineData("sinh hoạt tại phuong mau", "mau")]
    [InlineData("Sinh 2003-04-05 tại đây", "2003-04-05")]
    [InlineData("chào đời 5.4.2003", "5.4.2003")]
    [InlineData("ngày 5 tháng 4 năm 2003", "thang 4")]
    public async Task Go_dia_chi_va_ngay_sinh_viet_lai(string later, string leak)
    {
        var result = await _anonymizer.AnonymizeAsync(Header + "Mục tiêu: học hỏi.\n" + later);

        var tail = result.Text[result.Text.IndexOf("Mục tiêu", StringComparison.Ordinal)..];
        Assert.DoesNotContain(leak, RemoveMarks(tail), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("CURRICULUM VITAE\nNguyễn Văn An\nDự án cá nhân của nguyen van an.", null)]
    [InlineData("Hồ sơ\nDự án: web bán hàng.\nLiên hệ NGUYEN VAN AN để biết thêm.", null)]
    [InlineData("Backend. Tài liệu do Nguyễn Văn An soạn.", null)]
    [InlineData("Tài liệu do Nguyễn Văn An soạn.", "Nguyen Van An")] // ho so dang ky khong dau, CV co dau
    public async Task Go_ten_lay_tu_ho_so_khi_CV_khong_gan_nhan(string cv, string? profileName)
    {
        var result = await _anonymizer.AnonymizeAsync(cv, new CandidatePii(profileName ?? "Nguyễn Văn An"));

        Assert.DoesNotContain("nguyen van an", RemoveMarks(result.Text), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[NAME]", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Go_email_dien_thoai_dia_chi_lay_tu_ho_so()
    {
        var owner = new CandidatePii(Email: "o'thu@example.com", Phone: "0912345678", Address: "45 Lê Thử, Cầu Mẫu");

        var result = await _anonymizer.AnonymizeAsync(
            "Gửi O'Thu@Example.com. Gọi 912345678 hay 84 912 345 678, 0912(345)678. Ở 45 le thu cau mau.", owner);

        Assert.DoesNotContain("example", result.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("o'", result.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("345", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("le thu", result.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Gop_dau_va_ky_tu_vo_hinh_tu_PDF_khong_lam_lot()
    {
        var decomposed = "Họ và tên: Trần Thị Bình\nXác nhận: Trần Thị Bình, sđt 0912\u200B345\u00AD678".Normalize(NormalizationForm.FormD);

        var result = await _anonymizer.AnonymizeAsync(decomposed + " \uD800");

        Assert.DoesNotContain("binh", RemoveMarks(result.Text), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[PHONE]", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("+1 202 555 0100")]
    [InlineData("+1 (202) 555-0100")]
    [InlineData("+44 20 7946 0958")]
    [InlineData("+65 6123 4567")]
    [InlineData("+81-3-1234-5678")]
    [InlineData("+441234567890")]
    [InlineData("(+49) 30 901820")]
    [InlineData("+84 (0) 912 345 678")]
    [InlineData("0912  345  678")]
    [InlineData("0912 - 345 - 678")]
    [InlineData("(028) 3812 3456")]
    public async Task Go_so_dien_thoai_quoc_te_va_cach_viet_thoang(string phone)
    {
        var result = await _anonymizer.AnonymizeAsync($"Liên hệ {phone} nhé. Kỹ năng C#");

        Assert.Contains("[PHONE]", result.Text, StringComparison.Ordinal);
        Assert.Equal("Liên hệ [PHONE] nhé. Kỹ năng C#", result.Text);
    }

    [Fact]
    public async Task So_nuoc_ngoai_khong_dau_cong_nhung_co_nhan_bi_go_ca_noi_lap_lai()
    {
        var result = await _anonymizer.AnonymizeAsync("Phone: 202-555-0100\nGọi lại 2025550100 hoặc 202 555 0100.");

        Assert.DoesNotContain("555", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2019 - 2022")]
    [InlineData("03/2020 - 06/2023")]
    [InlineData("05.2019 - 08.2021")]
    [InlineData("06/2024 - nay")]
    [InlineData("5+ năm kinh nghiệm")]
    [InlineData("C++ 11 14 17 20")]
    [InlineData("tăng + 2019 - 2021")]
    [InlineData("Mobile: 2019 - 2022")]
    [InlineData("GPA 3.6/4.0, IELTS 7.5, TOEIC 900")]
    [InlineData("doanh thu +25% trong 12 tháng")]
    [InlineData("tư vấn an ninh mạng")]
    [InlineData("Tư Vấn An Ninh")]
    [InlineData("văn hoá an toàn")]
    [InlineData("Spring Boot, ASP.NET Core, Node.js, .NET 8")]
    [InlineData("Đồ án 01 2019 - 2020")]
    [InlineData("Dự án 01\n2019 - 2020")]
    [InlineData("tổng quan 1 dự án")]
    [InlineData("tiếng anh Giao Tiếp tốt, giao tiếp tiếng Anh")]
    public async Task Khong_che_nham(string keep)
    {
        var result = await _anonymizer.AnonymizeAsync(
            "Họ và tên: Nguyễn Văn An\nMô tả: " + keep + "\nHết.", new CandidatePii("Nguyễn Văn An", "an@example.com"));

        Assert.Contains("Mô tả: " + keep + "\n", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Backend Developer\nTôi là Backend Developer.", "Tôi là Backend Developer.")]
    [InlineData("Curriculum Vitae\nXem curriculum vitae đính kèm.", "Xem curriculum vitae đính kèm.")]
    [InlineData("Software Engineer\nLàm Software Engineer 2 năm.", "Làm Software Engineer 2 năm.")]
    [InlineData("Kế Toán Trưởng\nTừng làm Kế Toán Trưởng 3 năm.", "Từng làm Kế Toán Trưởng 3 năm.")]
    [InlineData("Địa chỉ: 5 Phố Mẫu, Quận 1, TP.HCM\nNắm tổng quan 1 hệ thống.", "Nắm tổng quan 1 hệ thống.")]
    [InlineData("Cấu hình IP address: quản lý, subnet mask\nDạy subnet mask cho mạng.", "Dạy subnet mask cho mạng.")]
    [InlineData("Project name: Online Shop\nDự án Online Shop dùng React.", "Dự án Online Shop dùng React.")]
    [InlineData("CV 2026\nĐịa chỉ: 1 Hải Phòng, Đà Nẵng\nLàm việc ở Đà Nẵng.", "Làm việc ở Đà Nẵng.")]
    public async Task Tieu_de_chuc_danh_va_tinh_thanh_khong_bi_go_khap_noi(string cv, string keep)
    {
        var result = await _anonymizer.AnonymizeAsync(cv);

        Assert.Contains(keep, result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Hoa_va_dau_kieu_cu_moi_la_mot()
    {
        var result = await _anonymizer.AnonymizeAsync("Người ký: Lê Thị Hoà.", new CandidatePii("Lê Thị Hòa"));

        Assert.Equal("Người ký: [NAME].", result.Text);
    }

    [Fact]
    public async Task CV_tai_len_viet_lai_ten_goi_so_va_tai_khoan_o_cho_khac()
    {
        const string cv = """
            TRẦN VĂN MẪU - Backend Developer
            Email: mau.tran99@example.com | Phone: +65 6123 4567
            Address: 7 Nguyen Thu Street, Cau Giay District, Ha Noi
            I am Mau, tôi là Mẫu. Call 6123 4567 or (65) 6123-4567.
            01/2021 - 12/2023 ABC Software, Cau Giay
            Skype: Mau.Tran99
            """;

        var result = await _anonymizer.AnonymizeAsync(cv, new CandidatePii("Trần Văn Mẫu"));

        foreach (var secret in new[] { "Mau", "Mẫu", "6123", "4567", "Cau Giay", "Nguyen Thu", "tran99" })
        {
            Assert.DoesNotContain(secret, result.Text, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("01/2021 - 12/2023 ABC Software", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ten_goi_trung_tu_thuong_chi_go_sau_loi_tu_gioi_thieu()
    {
        var result = await _anonymizer.AnonymizeAsync(
            "I am an engineer. An toàn thông tin. I am An.", new CandidatePii("Lê Văn An"));

        Assert.Equal("I am an engineer. An toàn thông tin. I am [NAME].", result.Text);
    }

    private static string RemoveMarks(string text)
        => new([.. text.Normalize(NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(c => c is 'đ' ? 'd' : c is 'Đ' ? 'D' : c)]);
}
