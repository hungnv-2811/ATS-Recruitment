using System.Security.Cryptography;
using System.Text;
using ATS.SharedKernel;

namespace ATS.AiScreening.Domain.Entities;

/// <summary>Lan cham phat sinh tu dau (FR-19).</summary>
public enum ScoringKind
{
    /// <summary>Ung vien xem truoc diem (UC-05).</summary>
    Preview = 0,

    /// <summary>HR chay sang loc lo (UC-03).</summary>
    Batch = 1,

    /// <summary>Cham le ngay sau khi nop don (UC-02).</summary>
    Apply = 2,
}

/// <summary>
/// Nhat ky MOI lan cham diem (<c>aiscreening.scoring_logs</c>, FR-19 / NFR-12). Khong co ten, email, noi dung
/// CV hay nhan xet cua AI, nhung user_id / cv_id / application_id van noi duoc toi mot nguoi: day la du lieu
/// GIA DANH, khong phai an danh. UC-12 va UC-13 cat cac id do, khong xoa dong (QĐ-D6).
/// </summary>
public sealed class ScoringLogEntry : Entity<Guid>
{
    private ScoringLogEntry()
    {
    }

    private ScoringLogEntry(Guid id)
        : base(id)
    {
    }

    /// <summary>Nguoi yeu cau: ung vien (xem truoc, nop don) hoac HR khoi chay lo.</summary>
    public Guid? UserId { get; private set; }

    public Guid JobId { get; private set; }

    public Guid? CvId { get; private set; }

    /// <summary>Null khi xem truoc (chua co don).</summary>
    public Guid? ApplicationId { get; private set; }

    public Guid? ScreeningJobId { get; private set; }

    /// <summary>SHA-256 cua ban CV DA AN DANH — khong phai cua CV goc.</summary>
    public string CvHash { get; private set; } = string.Empty;

    public ScoringKind Kind { get; private set; }

    public bool CacheHit { get; private set; }

    public string AdapterUsed { get; private set; } = string.Empty;

    public string ModelVersion { get; private set; } = string.Empty;

    public string PromptVersion { get; private set; } = string.Empty;

    public int Score { get; private set; }

    /// <summary>Diem chinh thuc cua don truoc lan cham nay (FR-22: moi lan doi diem deu co dau vet).</summary>
    public int? PreviousScore { get; private set; }

    public string? PreviousAdapterUsed { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? AnonymizedAt { get; private set; }

    public static ScoringLogEntry Record(
        ScoringKind kind,
        Guid? userId,
        Guid jobId,
        Guid cvId,
        string anonymizedCvText,
        bool cacheHit,
        ScreeningResult result,
        string modelVersion,
        string promptVersion,
        DateTimeOffset now,
        AiScore? previous = null,
        Guid? applicationId = null,
        Guid? screeningJobId = null)
    {
        ArgumentNullException.ThrowIfNull(anonymizedCvText);
        ArgumentNullException.ThrowIfNull(result);

        return new ScoringLogEntry(Guid.CreateVersion7())
        {
            Kind = kind,
            UserId = userId,
            JobId = jobId,
            CvId = cvId,
            ApplicationId = applicationId,
            ScreeningJobId = screeningJobId,
            CvHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anonymizedCvText))).ToLowerInvariant(),
            CacheHit = cacheHit,
            AdapterUsed = result.AdapterUsed,
            ModelVersion = modelVersion,
            PromptVersion = promptVersion,
            Score = result.Score.Value,
            PreviousScore = previous?.Score,
            PreviousAdapterUsed = previous?.Score is null ? null : previous.AdapterUsed,
            CreatedAt = now,
        };
    }

    /// <summary>QĐ-D6: go moi id noi toi ung vien; giu tin, ma bam, nguon diem, mo hinh, diem, thoi diem.</summary>
    public void Anonymize(DateTimeOffset now)
    {
        UserId = null;
        CvId = null;
        ApplicationId = null;
        AnonymizedAt = now;
    }
}
