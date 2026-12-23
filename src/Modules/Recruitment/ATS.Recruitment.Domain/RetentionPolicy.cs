namespace ATS.Recruitment.Domain;

/// <summary>
/// QĐ-C1 (docs/phan-tich.md muc 3.9, FR-21, UC-13): ho so bi Tu choi duoc an danh sau 30 ngay; neu ung vien
/// da dong y giu ho so (va chua rut) thi sau 12 thang. Luat BVDLCN 2025 Dieu 25: khong tuyen thi phai xoa,
/// huy, tru khi co thoa thuan khac — "thoa thuan" o day la o dong y, mac dinh khong tich.
/// </summary>
/// <remarks>
/// Ham thuan, khong I/O: Worker (UC-13) goi <see cref="IsDue"/> cho tung ho so. Thoi han la cau hinh;
/// gia tri mac dinh la lua chon cua nhom, chua co y kien luat su.
/// </remarks>
public sealed record RetentionPolicy(int RejectedRetentionDays = 30, int ConsentRetentionMonths = 12)
{
    public static RetentionPolicy Default { get; } = new();

    /// <summary>Thoi diem phai an danh ho so; null neu ho so khong thuoc dien (chua bi Tu choi).</summary>
    /// <param name="rejectedAt">Thoi diem HR chuyen ho so sang Tu choi.</param>
    /// <param name="consentToKeep">Ung vien dong y giu ho so va chua rut dong y.</param>
    /// <param name="consentWithdrawnAt">Luc rut dong y. Rut SAU khi da bi Tu choi thi den han ngay (FR-21).</param>
    public DateTimeOffset? DueAt(
        ApplicationStatus status, DateTimeOffset rejectedAt, bool consentToKeep, DateTimeOffset? consentWithdrawnAt = null)
    {
        if (RejectedRetentionDays < 0 || ConsentRetentionMonths < 0)
        {
            throw new InvalidOperationException("Thoi han luu tru khong duoc am.");
        }

        if (status != ApplicationStatus.Rejected)
        {
            return null;
        }

        if (consentToKeep)
        {
            return rejectedAt.AddMonths(ConsentRetentionMonths);
        }

        var byDefault = rejectedAt.AddDays(RejectedRetentionDays);
        return consentWithdrawnAt > rejectedAt && consentWithdrawnAt < byDefault ? consentWithdrawnAt : byDefault;
    }

    /// <summary>Da den han an danh chua. Dung han (bang dung thoi diem) tinh la da den han.</summary>
    public bool IsDue(
        ApplicationStatus status, DateTimeOffset rejectedAt, bool consentToKeep, DateTimeOffset now,
        DateTimeOffset? consentWithdrawnAt = null)
        => DueAt(status, rejectedAt, consentToKeep, consentWithdrawnAt) is { } due && now >= due;
}
