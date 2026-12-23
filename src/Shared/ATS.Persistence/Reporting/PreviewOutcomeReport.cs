using System.Data;
using Microsoft.EntityFrameworkCore;

namespace ATS.Persistence.Reporting;

/// <summary>MT1 / FR-20: luot xem truoc diem dan toi hanh vi gi trong 72 gio (QĐ-D4).</summary>
public interface IPreviewOutcomeReport
{
    /// <param name="hrOwnerUserId">Chi tinh tin cua HR nay; <c>null</c> = toan he thong (Admin).</param>
    Task<PreviewOutcomeDto> GetAsync(Guid? hrOwnerUserId, CancellationToken ct = default);
}

/// <param name="Applied">Nop dung CV vua xem.</param>
/// <param name="AppliedWithOtherCv">Nop cung tin bang CV khac.</param>
/// <param name="NotApplied">Khong nop trong 72 gio.</param>
/// <param name="Pending">Chua nop va CHUA du 72 gio — chua ket luan duoc, khong tinh vao ty le.</param>
/// <param name="Excluded">Xem sau khi da nop, hoac nhat ky da an danh (UC-12) — khong thuoc MT1.</param>
/// <param name="ChangedDecisionRate">MT1 = (nop CV khac + khong nop) / (ba nhom da ket luan); null khi chua co luot nao.</param>
public sealed record PreviewOutcomeDto(
    int WindowHours,
    int Applied,
    int AppliedWithOtherCv,
    int NotApplied,
    int Pending,
    int Excluded,
    double? ChangedDecisionRate);

/// <summary>Noi trai nhat ky cham (Preview) voi applications bang SQL tho — cung ly do voi DashboardReportService.</summary>
public sealed class PreviewOutcomeReport : IPreviewOutcomeReport
{
    public const int WindowHours = 72;

    public const string SqlText = """
        WITH previews AS (
            SELECT l.cv_id, l.created_at, a.cv_id AS applied_cv_id, a.applied_at,
                   (l.user_id IS NULL OR l.cv_id IS NULL) AS anonymized
            FROM   aiscreening.scoring_logs l
            JOIN   recruitment.jobs j              ON j.id = l.job_id
            LEFT   JOIN recruitment.candidates c   ON c.user_id = l.user_id
            LEFT   JOIN recruitment.applications a ON a.job_id = l.job_id AND a.candidate_id = c.id
            WHERE  l.kind = 'Preview' AND (@all OR j.hr_owner_id = @user_id)
        )
        SELECT CASE
                 WHEN anonymized OR applied_at < created_at                     THEN 'excluded'
                 WHEN applied_at <= created_at + make_interval(hours => @hours) THEN
                      CASE WHEN applied_cv_id = cv_id THEN 'applied' ELSE 'other_cv' END
                 WHEN @now < created_at + make_interval(hours => @hours)        THEN 'pending'
                 ELSE 'not_applied'
               END AS outcome,
               COUNT(*)::int AS n
        FROM   previews
        GROUP  BY 1;
        """;

    private readonly AtsDbContext _db;
    private readonly TimeProvider _clock;

    public PreviewOutcomeReport(AtsDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PreviewOutcomeDto> GetAsync(Guid? hrOwnerUserId, CancellationToken ct = default)
    {
        var connection = _db.Database.GetDbConnection();
        await _db.Database.OpenConnectionAsync(ct).ConfigureAwait(false);
        try
        {
            var command = connection.CreateCommand();
            await using (command.ConfigureAwait(false))
            {
                command.CommandText = SqlText;
                void Add(string name, DbType type, object value)
                {
                    var p = command.CreateParameter();
                    (p.ParameterName, p.DbType, p.Value) = (name, type, value);
                    command.Parameters.Add(p);
                }

                Add("all", DbType.Boolean, hrOwnerUserId is null);
                Add("user_id", DbType.Guid, hrOwnerUserId ?? Guid.Empty);
                Add("hours", DbType.Int32, WindowHours);
                Add("now", DbType.DateTimeOffset, _clock.GetUtcNow());

                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
                await using (reader.ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        counts[reader.GetString(0)] = reader.GetInt32(1);
                    }
                }

                return Build(counts);
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync().ConfigureAwait(false);
        }
    }

    public static PreviewOutcomeDto Build(IReadOnlyDictionary<string, int> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var applied = counts.GetValueOrDefault("applied");
        var other = counts.GetValueOrDefault("other_cv");
        var none = counts.GetValueOrDefault("not_applied");
        var concluded = applied + other + none;
        return new PreviewOutcomeDto(
            WindowHours,
            applied,
            other,
            none,
            counts.GetValueOrDefault("pending"),
            counts.GetValueOrDefault("excluded"),
            concluded == 0 ? null : Math.Round((double)(other + none) / concluded, 4));
    }
}
