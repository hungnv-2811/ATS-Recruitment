namespace ATS.Persistence.Reporting;

/// <summary>Truy van dashboard (tuan 9). Doc thuan, JOIN xuyen 3 schema.</summary>
public interface IDashboardReportService
{
    /// <param name="hrOwnerUserId">
    /// Id HR (identity.users) — chi tinh tin co <c>jobs.hr_owner_id</c> nay.
    /// <c>null</c> = toan he thong (Admin).
    /// </param>
    /// <param name="today">Ngay theo gio Viet Nam; tin co <c>jobs.deadline</c> truoc ngay nay khong tinh la dang mo.</param>
    /// <param name="ct">Token huy.</param>
    Task<DashboardDto> GetDashboardAsync(Guid? hrOwnerUserId, DateOnly today, CancellationToken ct = default);
}
