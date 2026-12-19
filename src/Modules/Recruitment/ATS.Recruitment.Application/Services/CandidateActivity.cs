namespace ATS.Recruitment.Application.Services;

/// <summary>
/// "Hoat dong gan nhat" cua ung vien — NC-11 trong khao-sat-v2.md.
/// </summary>
/// <remarks>
/// <para>
/// Hoc tu ITviec AI Match (uu tien ung vien co hoat dong trong 30 ngay), nhung CHI HIEN THI cho HR,
/// KHONG dua vao thu tu xep hang: thu tu xep hang cua SmartATS chi dua vao diem AI kem nhan nguon,
/// tron them mot yeu to an se lam HR khong giai thich duoc vi sao ung vien A dung truoc B.
/// </para>
/// <para>
/// Chi tinh tu hanh dong CUA UNG VIEN da co trong du lieu (nop don, tai CV). Khong tinh
/// <c>Application.UpdatedAt</c> vi do la HR doi trang thai. Khong them cot, khong migration.
/// </para>
/// <para>
/// Toi thieu hoa du lieu (Nghi dinh 356/2025): HR chi nhan MOT moc thoi gian, khong biet ung vien
/// da nop vao tin nao khac hay tai bao nhieu CV.
/// </para>
/// </remarks>
public static class CandidateActivity
{
    /// <summary>Trong so ngay nay tinh la "dang tim viec" — cung moc 30 ngay voi ITviec.</summary>
    public const int RecentWindowDays = 30;

    public static DateTimeOffset? LastActiveAt(
        IEnumerable<DateTimeOffset> appliedAt,
        IEnumerable<DateTimeOffset> cvUploadedAt)
    {
        ArgumentNullException.ThrowIfNull(appliedAt);
        ArgumentNullException.ThrowIfNull(cvUploadedAt);

        var all = appliedAt.Concat(cvUploadedAt).ToList();
        return all.Count == 0 ? null : all.Max();
    }

    public static bool IsRecentlyActive(DateTimeOffset? lastActiveAt, DateTimeOffset now)
        => lastActiveAt is { } at && now - at <= TimeSpan.FromDays(RecentWindowDays);
}
