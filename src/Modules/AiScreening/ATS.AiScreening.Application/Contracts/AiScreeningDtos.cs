using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;

namespace ATS.AiScreening.Application.Contracts;

// DTO cua bang "AI — TV4" trong docs/contracts.md muc 8.3. Doi ten/thu tu truong = bao TV3 truoc.

public sealed record ScorePreviewRequest(Guid CvId, Guid JobId);

/// <param name="Guidance">Huong dan doc diem (nguong 75, canh bao nhoi tu khoa) — xem Scoring.FitGuidance.</param>
public sealed record ScorePreviewResponse(
    int Score,
    string Summary,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Gaps,
    string AdapterUsed,
    bool CacheHit,
    int PreviewRemainingToday,
    FitGuidanceDto Guidance,
    IReadOnlyList<RequirementCheckDto> Requirements,
    IReadOnlyList<OtherCvMatchDto> OtherCvMatches);

/// <param name="Status">"Met" | "Unclear" | "NotFound" (khong thay trong CV, khong phai "khong biet").</param>
/// <param name="Evidence">Doan trich nguyen van tu CV DA AN DANH; null neu khong co hoac CV khong con.</param>
public sealed record RequirementCheckDto(string Requirement, bool IsRequired, string Status, string? Evidence)
{
    /// <param name="cvText">Van ban CV da an danh da dung de doi chieu; null thi khong tra trich dan.</param>
    public static IReadOnlyList<RequirementCheckDto> From(IReadOnlyList<RequirementCheck> checks, string? cvText)
    {
        ArgumentNullException.ThrowIfNull(checks);
        return [.. checks.Select(c => new RequirementCheckDto(
            c.Requirement, c.IsRequired, c.Status.ToString(), cvText is null ? null : c.Quote(cvText)))];
    }
}

/// <summary>CV khac cua CHINH ung vien co ghi ky nang ma CV dang xem chua ghi. Khong bao gio tra cho HR.</summary>
public sealed record OtherCvMatchDto(Guid CvId, string CvName, IReadOnlyList<string> Skills);

/// <param name="Level">"Strong" (&gt;= nguong) | "Partial" (50–nguong) | "Low" (&lt; 50).</param>
/// <param name="RecommendThreshold">Nguong khuyen nghi nop (75), gui kem de UI khong viet cung con so.</param>
/// <param name="KeywordStuffingSuspected">Heuristic nghi CV lap tu khoa de lay diem. Chi de nhac ung vien.</param>
/// <param name="RepeatedSkills">Ky nang cua JD bi lap qua nhieu lan trong CV (co the rong ke ca khi nghi nhoi theo ti le).</param>
public sealed record FitGuidanceDto(
    string Level,
    int RecommendThreshold,
    bool KeywordStuffingSuspected,
    IReadOnlyList<string> RepeatedSkills);

public sealed record QuotaDto(
    int PreviewUsedToday,
    int PreviewLimitPerDay,
    int PreviewRemainingToday,
    int BatchUsedToday,
    int BatchLimitPerDay,
    DateTimeOffset ResetsAt)
{
    public static QuotaDto From(QuotaStatus status, DateTimeOffset resetsAt)
    {
        ArgumentNullException.ThrowIfNull(status);
        return new QuotaDto(
            status.PreviewUsedToday,
            status.PreviewLimitPerDay,
            status.PreviewRemainingToday,
            status.BatchUsedToday,
            status.BatchLimitPerDay,
            resetsAt);
    }
}

public sealed record StartScreeningRequest(Guid JobId);

/// <param name="Status">"Queued" | "Running" | "Done" | "Cancelled".</param>
public sealed record ScreeningJobDto(
    Guid Id,
    Guid JobId,
    int TargetCount,
    int DoneCount,
    int FailedCount,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt)
{
    public static ScreeningJobDto From(ScreeningJob job)
    {
        ArgumentNullException.ThrowIfNull(job);
        return new ScreeningJobDto(
            job.Id,
            job.JobId,
            job.TargetCount,
            job.DoneCount,
            job.FailedCount,
            job.Status.ToString(),
            job.StartedAt,
            job.FinishedAt);
    }
}

/// <param name="AdapterUsed">"OpenAI" | "Embedding" | "Keyword" | "Fake"; null khi chua co diem.</param>
/// <param name="ScreeningStatus">"Pending" | "Processing" | "Scored" | "Failed".</param>
public sealed record AiScoreDto(
    Guid ApplicationId,
    int? Score,
    string? Summary,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Gaps,
    string? AdapterUsed,
    string ScreeningStatus,
    DateTimeOffset? ScoredAt,
    IReadOnlyList<RequirementCheckDto> Requirements)
{
    /// <param name="cvText">Xem <see cref="RequirementCheckDto.From"/>.</param>
    public static AiScoreDto From(AiScore score, string? cvText)
    {
        ArgumentNullException.ThrowIfNull(score);
        return new AiScoreDto(
            score.ApplicationId,
            score.Score,
            score.Summary,
            score.Strengths,
            score.Gaps,
            score.AdapterUsed,
            score.ScreeningStatus.ToString(),
            score.ScoredAt,
            RequirementCheckDto.From(score.RequirementChecks, cvText));
    }

    /// <summary>Don chua tung duoc xep hang doi — van hien, cot diem trong (RB9).</summary>
    public static AiScoreDto PendingFor(Guid applicationId)
        => new(applicationId, null, null, [], [], null, nameof(Domain.ScreeningStatus.Pending), null, []);
}

/// <param name="Category">"technical" | "behavioral" | "situational".</param>
/// <param name="Source">"AI" | "Manual" | "Template".</param>
public sealed record InterviewQuestionDto(string Category, string Question, string Source)
{
    public static InterviewQuestionDto From(InterviewQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return new InterviewQuestionDto(question.Category, question.Question, question.Source);
    }
}

public sealed record SaveQuestionsRequest(IReadOnlyList<InterviewQuestionDto> Questions);

/// <summary>Mot dong nhat ky cham (FR-19). <c>CvHash</c> la ma bam CV da an danh, rut gon 12 ky tu.</summary>
/// <param name="Kind">"Preview" | "Batch" | "AutoOnApply".</param>
/// <param name="PreviousScore">Diem chinh thuc cu ma lan cham nay thay; null neu khong thay diem nao.</param>
public sealed record ScoringLogDto(
    Guid Id,
    DateTimeOffset CreatedAt,
    string Kind,
    Guid? ApplicationId,
    string CvHash,
    bool CacheHit,
    string AdapterUsed,
    string ModelVersion,
    string PromptVersion,
    int Score,
    bool AppliedToApplication,
    int? PreviousScore,
    string? PreviousAdapterUsed)
{
    public static ScoringLogDto From(ScoringLogEntry e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return new ScoringLogDto(
            e.Id, e.CreatedAt, e.Kind.ToString(), e.ApplicationId, e.CvHash[..Math.Min(12, e.CvHash.Length)], e.CacheHit,
            e.AdapterUsed, e.ModelVersion, e.PromptVersion, e.Score, e.AppliedToApplication, e.PreviousScore, e.PreviousAdapterUsed);
    }
}

public sealed record ScoringLogPage(IReadOnlyList<ScoringLogDto> Items, int Total, int Page, int PageSize);
