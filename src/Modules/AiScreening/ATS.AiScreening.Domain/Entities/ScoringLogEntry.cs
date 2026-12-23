using ATS.SharedKernel;

namespace ATS.AiScreening.Domain.Entities;

/// <summary>Lan cham nay do dau ma co.</summary>
public enum ScoringKind
{
    /// <summary>Ung vien xem truoc diem (UC-05).</summary>
    Preview = 0,

    /// <summary>HR chay sang loc lo (UC-03).</summary>
    Batch = 1,

    /// <summary>He thong tu cham mot don ngay sau khi nop (UC-02).</summary>
    AutoOnApply = 2,
}

/// <summary>Ngu canh cua mot lan cham — moi thu nhat ky can ngoai chinh ket qua.</summary>
/// <param name="RequestedByUserId">Nguoi yeu cau: ung vien (Preview) / HR (Batch) / null (AutoOnApply).</param>
/// <param name="ApplicationId">Don duoc cham; null khi xem truoc luc chua nop.</param>
/// <param name="ScreeningJobId">Lo sang loc; null khi khong thuoc lo nao.</param>
public sealed record ScoringContext(
    ScoringKind Kind,
    Guid? RequestedByUserId,
    Guid JobId,
    Guid CvId,
    string CvHash,
    Guid? ApplicationId = null,
    Guid? ScreeningJobId = null);

/// <summary>
/// FR-19 / NFR-12: nhat ky MOI lan cham cho ra diem (bang <c>aiscreening.scoring_logs</c>) — ke ca lan
/// trung cache. Chi them dong, khong sua; ngoai le duy nhat la <see cref="Anonymize"/> va <see cref="AnonymizeExpired"/> (QĐ-D6).
/// </summary>
/// <remarks>
/// KHONG luu noi dung CV hay JD, chi luu ma bam. <see cref="PreviousScore"/>/<see cref="PreviousAdapterUsed"/>
/// co gia tri khi lan cham nay THAY diem chinh thuc cua don (QĐ-C2 y 3: moi lan doi diem phai co dau vet).
/// </remarks>
public sealed class ScoringLogEntry : Entity<Guid>
{
    /// <summary>Danh cho EF Core.</summary>
    private ScoringLogEntry()
    {
    }

    private ScoringLogEntry(Guid id)
        : base(id)
    {
    }

    public ScoringKind Kind { get; private set; }

    /// <summary>Null khi he thong tu cham, hoac khi ung vien da xoa tai khoan.</summary>
    public Guid? UserId { get; private set; }

    public Guid JobId { get; private set; }

    /// <summary>Null khi ung vien da xoa tai khoan (UC-12).</summary>
    public Guid? CvId { get; private set; }

    /// <summary>SHA-256 cua van ban CV DA an danh — dung thu AI nhin thay, khong phai CV tho.</summary>
    public string CvHash { get; private set; } = string.Empty;

    public Guid? ApplicationId { get; private set; }

    public Guid? ScreeningJobId { get; private set; }

    public bool CacheHit { get; private set; }

    public string AdapterUsed { get; private set; } = string.Empty;

    public string ModelVersion { get; private set; } = string.Empty;

    public string PromptVersion { get; private set; } = string.Empty;

    public int Score { get; private set; }

    /// <summary>true neu lan cham nay tro thanh diem chinh thuc cua don.</summary>
    public bool AppliedToApplication { get; private set; }

    public int? PreviousScore { get; private set; }

    public string? PreviousAdapterUsed { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? AnonymizedAt { get; private set; }

    public static ScoringLogEntry Create(
        ScoringContext context,
        ScreeningResult result,
        bool cacheHit,
        string modelVersion,
        string promptVersion,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(result);

        return new ScoringLogEntry(Guid.CreateVersion7())
        {
            Kind = context.Kind,
            UserId = context.RequestedByUserId,
            JobId = context.JobId,
            CvId = context.CvId,
            CvHash = context.CvHash,
            ApplicationId = context.ApplicationId,
            ScreeningJobId = context.ScreeningJobId,
            CacheHit = cacheHit,
            AdapterUsed = result.AdapterUsed,
            ModelVersion = modelVersion,
            PromptVersion = promptVersion,
            Score = result.Score.Value,
            CreatedAt = now,
        };
    }

    /// <summary>Ghi nhan lan cham nay da thanh diem chinh thuc cua <paramref name="applicationId"/>, thay cho diem cu (neu co).</summary>
    public void MarkApplied(Guid applicationId, int? previousScore, string? previousAdapterUsed)
    {
        ApplicationId = applicationId;
        AppliedToApplication = true;
        PreviousScore = previousScore;
        PreviousAdapterUsed = previousAdapterUsed;
    }

    /// <summary>
    /// QĐ-D6: ung vien xoa tai khoan → bo <c>cv_id</c>, va bo <c>user_id</c> neu nguoi yeu cau chinh la
    /// ung vien do. Lan cham do HR chay thi giu id HR: do khong phai du lieu cua ung vien. Goi lai la vo hai.
    /// </summary>
    public void Anonymize(Guid candidateUserId, DateTimeOffset now)
    {
        CvId = null;
        if (UserId == candidateUserId)
        {
            UserId = null;
        }

        AnonymizedAt ??= now;
    }

    /// <summary>UC-13: ho so het han luu tru nhung tai khoan con — cat ca <c>application_id</c>.</summary>
    public void AnonymizeExpired(Guid candidateUserId, DateTimeOffset now)
    {
        Anonymize(candidateUserId, now);
        ApplicationId = null;
    }
}
