using ATS.SharedKernel;

namespace ATS.AiScreening.Domain.Entities;

/// <summary>
/// ANH CHUP diem AI cua mot don ung tuyen (bang <c>aiscreening.ai_scores</c>) — dung con so
/// HR da nhin thay. Moi don toi da MOT dong (unique <c>application_id</c>); cham lai thi cap nhat.
/// </summary>
/// <remarks>
/// Sao chep score/summary tu cache thay vi chi tro sang: doi prompt sau nay thi cache cu vo dung,
/// nhung diem HR da can cu de quyet dinh van phai con nguyen (database-design.md muc 2).
/// <see cref="ScreeningStatus"/> doc lap voi trang thai ung tuyen (RB9).
/// </remarks>
public sealed class AiScore : Entity<Guid>
{
    private AiScore(Guid id, Guid applicationId, DateTimeOffset now)
        : base(id)
    {
        ApplicationId = applicationId;
        ScreeningStatus = ScreeningStatus.Pending;
        UpdatedAt = now;
    }

    /// <summary>Danh cho EF Core.</summary>
    private AiScore()
    {
    }

    public Guid ApplicationId { get; private set; }

    /// <summary>0–100; null khi chua cham xong hoac Failed.</summary>
    public int? Score { get; private set; }

    public string? Summary { get; private set; }

    public IReadOnlyList<string> Strengths { get; private set; } = [];

    public IReadOnlyList<string> Gaps { get; private set; } = [];

    public IReadOnlyList<RequirementCheck> RequirementChecks { get; private set; } = [];

    public ScreeningStatus ScreeningStatus { get; private set; }

    /// <summary>"OpenAI" | "Embedding" | "Keyword" | "Fake" — mot phan cua ket qua, khong phai cot debug.</summary>
    public string? AdapterUsed { get; private set; }

    public string? ModelVersion { get; private set; }

    /// <summary>Dong cache sinh ra ket qua nay; null khi Keyword (khong ghi cache).</summary>
    public Guid? CacheId { get; private set; }

    /// <summary>Ly do that bai (khong chua noi dung CV) — de HR/dev biet vi sao Failed.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>
    /// Ma bam cua (CV da an danh, JD) sinh ra diem nay — de biet lan cham sau co CUNG dau vao khong (QĐ-C2 y 4).
    /// Null voi dong cu truoc khi co cot nay.
    /// </summary>
    public string? InputHash { get; private set; }

    public bool IsHumanReviewed { get; private set; }

    public DateTimeOffset? ScoredAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static AiScore CreatePending(Guid applicationId, DateTimeOffset now)
    {
        if (applicationId == Guid.Empty)
        {
            throw new ArgumentException("ApplicationId khong duoc rong.", nameof(applicationId));
        }

        return new AiScore(Guid.CreateVersion7(), applicationId, now);
    }

    /// <summary>Xep lai vao hang doi (cham lai). Giu diem cu cho toi khi co diem moi.</summary>
    public void MarkPending(DateTimeOffset now)
    {
        ScreeningStatus = ScreeningStatus.Pending;
        FailureReason = null;
        UpdatedAt = now;
    }

    public void MarkProcessing(DateTimeOffset now)
    {
        ScreeningStatus = ScreeningStatus.Processing;
        UpdatedAt = now;
    }

    public void MarkScored(ScreeningResult result, string modelVersion, Guid? cacheId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(result);

        Score = result.Score.Value;
        Summary = result.Summary;
        Strengths = result.Strengths.ToArray();
        Gaps = result.Gaps.ToArray();
        RequirementChecks = result.Requirements.ToArray();
        AdapterUsed = result.AdapterUsed;
        ModelVersion = modelVersion;
        CacheId = cacheId;
        ScreeningStatus = ScreeningStatus.Scored;
        FailureReason = null;
        ScoredAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// Dua ket qua moi thanh diem chinh thuc theo QĐ-C2: cung dau vao thi tang THAP hon khong duoc thay
    /// tang cao hon (AI loi, lo roi xuong Tu khoa → giu diem AI). Dau vao doi (HR sua JD) thi diem cu het
    /// hieu luc, ket qua moi luon thay.
    /// </summary>
    /// <returns>true neu ket qua moi da thanh diem chinh thuc.</returns>
    public bool TryApply(ScreeningResult result, string modelVersion, Guid? cacheId, string inputHash, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(result);

        var sameInput = InputHash is null || string.Equals(InputHash, inputHash, StringComparison.Ordinal);
        if (Score is not null && sameInput && ScoreTier.Rank(result.AdapterUsed) < ScoreTier.Rank(AdapterUsed))
        {
            MarkRetryFailed($"tầng {AdapterUsed} không phản hồi, lần này chỉ có điểm {result.AdapterUsed}", now);
            return false;
        }

        MarkScored(result, modelVersion, cacheId, now);
        InputHash = inputHash;
        return true;
    }

    /// <summary>
    /// QĐ-C2: lan cham LAI bi loi thi KHONG xoa diem chinh thuc da co. Con diem → giu nguyen diem, nguon,
    /// ly do; tro lai <c>Scored</c> va ghi ly do loi de HR biet lan cham lai khong thanh. Chua co diem → <see cref="MarkFailed"/>.
    /// </summary>
    public void MarkRetryFailed(string reason, DateTimeOffset now)
    {
        if (Score is null || AdapterUsed is null)
        {
            MarkFailed(reason, now);
            return;
        }

        var note = "Lần chấm lại lỗi, giữ điểm trước: " + reason;
        ScreeningStatus = ScreeningStatus.Scored;
        FailureReason = note.Length > 500 ? note[..500] : note;
        UpdatedAt = now;
    }

    /// <summary>Diem hien tai chua phai tang AI (xem <see cref="ScoreTier"/>).</summary>
    public bool IsProvisional => ScoreTier.IsProvisional(AdapterUsed);

    public void MarkFailed(string reason, DateTimeOffset now)
    {
        Score = null;
        Summary = null;
        Strengths = [];
        Gaps = [];
        RequirementChecks = [];
        AdapterUsed = null;
        CacheId = null;
        ScreeningStatus = ScreeningStatus.Failed;
        FailureReason = reason.Length > 500 ? reason[..500] : reason;
        UpdatedAt = now;
    }
}
