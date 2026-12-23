using ATS.AiScreening.Domain.Services;
using Xunit;

namespace ATS.AiScreening.Tests;

public sealed class AnonymizerGenderAddressTests
{
    [Theory]
    [InlineData("CV\nNam | 1993", "Nam")]
    [InlineData("CV\n1999 | Female | Huế", "Female")]
    [InlineData("CV\n- Nữ\n- khác", "Nữ")]
    [InlineData("CV\n1999 | Female | Huế", "Huế")]
    [InlineData("CV\n- 120 Nguyễn Trãi, Thanh Xuân, Hà Nội", "Nguyễn Trãi")]
    [InlineData("CV\nQ.3, TP.HCM\r\nx", "Q.3")]
    [InlineData("CV\nĐC: Số 55 Lê Duẩn", "Lê Duẩn")]
    [InlineData("CV\n1996-08-21 | Nữ", "1996")]
    [InlineData("CV\nNam - 1993", "1993")]
    [InlineData("CV\nPassport No.: B9876543", "B9876543")]
    [InlineData("CV\nCMND cũ: 123456789", "123456789")]
    [InlineData("CV\nInstagram: @ten_toi", "@ten_toi")]
    [InlineData("CV\nCONTACT\nLÊ HOÀNG NAM", "HOÀNG")]
    [InlineData("Nguyễn Anh Tuấn (Ryan Nguyen)\nx", "Ryan")]
    public async Task Che_gioi_tinh_va_dia_chi_khong_nhan(string cv, string leaked)
        => Assert.DoesNotContain(leaked, (await new SimpleAnonymizer().AnonymizeAsync(cv)).Text);

    [Theory]
    [InlineData("CV\nThị trường Việt Nam, Đông Nam Á")]
    [InlineData("CV\n3 năm làm việc tại Hà Nội cho khách hàng Nhật")]
    [InlineData("CV\nKỹ năng: Java, Docker")]
    public async Task Khong_xoa_nham(string cv)
        => Assert.Equal(cv, (await new SimpleAnonymizer().AnonymizeAsync(cv)).Text);
}