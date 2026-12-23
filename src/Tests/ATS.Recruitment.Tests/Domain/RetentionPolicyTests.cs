using ATS.Recruitment.Domain;
using Xunit;

namespace ATS.Recruitment.Tests.Domain;

/// <summary>QĐ-C1: kiem chung dung nhu docs/phan-tich.md muc 3.9 ghi.</summary>
public sealed class RetentionPolicyTests
{
    private static readonly DateTimeOffset RejectedAt = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(7));

    private readonly RetentionPolicy _policy = RetentionPolicy.Default;

    [Fact]
    public void Ngay_29_con_giu_ngay_30_den_han()
    {
        Assert.False(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: false, RejectedAt.AddDays(29)));
        Assert.True(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: false, RejectedAt.AddDays(30)));
        Assert.True(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: false, RejectedAt.AddDays(31)));
    }

    [Fact]
    public void Co_dong_y_thi_giu_12_thang()
    {
        Assert.False(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: true, RejectedAt.AddDays(31)));
        Assert.False(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: true, RejectedAt.AddMonths(12).AddSeconds(-1)));
        Assert.True(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: true, RejectedAt.AddMonths(12)));
    }

    [Fact]
    public void Rut_dong_y_thi_ap_lai_moc_30_ngay()
    {
        var now = RejectedAt.AddDays(45);

        Assert.False(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: true, now));
        Assert.True(_policy.IsDue(ApplicationStatus.Rejected, RejectedAt, consentToKeep: false, now));
    }

    [Fact]
    public void Rut_sau_khi_bi_tu_choi_thi_den_han_ngay_nhung_khong_qua_moc_30_ngay()
    {
        DateTimeOffset? Due(int withdrawnDay)
            => _policy.DueAt(ApplicationStatus.Rejected, RejectedAt, consentToKeep: false, RejectedAt.AddDays(withdrawnDay));

        Assert.Equal(RejectedAt.AddDays(5), Due(5));
        Assert.Equal(RejectedAt.AddDays(30), Due(45));
        Assert.Equal(RejectedAt.AddDays(30), Due(-1)); // rut truoc khi bi tu choi = chua tung dong y
    }

    [Theory]
    [InlineData(ApplicationStatus.Applied)]
    [InlineData(ApplicationStatus.Screening)]
    [InlineData(ApplicationStatus.Interview)]
    [InlineData(ApplicationStatus.Hired)]
    public void Ho_so_chua_bi_tu_choi_khong_bao_gio_den_han(ApplicationStatus status)
    {
        Assert.Null(_policy.DueAt(status, RejectedAt, consentToKeep: false));
        Assert.False(_policy.IsDue(status, RejectedAt, consentToKeep: false, RejectedAt.AddYears(5)));
    }

    [Fact]
    public void Thoi_han_cau_hinh_duoc()
    {
        var strict = new RetentionPolicy(RejectedRetentionDays: 7, ConsentRetentionMonths: 6);

        Assert.Equal(RejectedAt.AddDays(7), strict.DueAt(ApplicationStatus.Rejected, RejectedAt, consentToKeep: false));
        Assert.Equal(RejectedAt.AddMonths(6), strict.DueAt(ApplicationStatus.Rejected, RejectedAt, consentToKeep: true));
    }

    [Fact]
    public void Thoi_han_am_bi_tu_choi()
        => Assert.Throws<InvalidOperationException>(
            () => new RetentionPolicy(RejectedRetentionDays: -1).DueAt(ApplicationStatus.Rejected, RejectedAt, false));
}
