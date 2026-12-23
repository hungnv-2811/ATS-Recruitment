using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Application.Ports;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Ports;
using ATS.AiScreening.Domain.Services;
using ATS.SharedKernel;

namespace ATS.AiScreening.Application.Handlers;

/// <summary>
/// UC-05: ung vien xem % phu hop CV ↔ tin TRUOC khi nop. Chay DONG BO trong API (ngoai le ADR-2).
/// </summary>
/// <remarks>
/// Thu tu bat buoc: kiem quyen → an danh → TRA CACHE → (truot) TRU LUOT → cham.
/// Tra cache truoc tru luot: xem lai diem cu bao nhieu lan cung khong ton tien, nen khong tinh (RB2).
/// Tran thoi gian <c>Ai:PreviewTimeoutSeconds</c> nam trong AiScoringPipeline: qua tran thi tang
/// Keyword tra diem, ung vien khong bao gio nhan loi timeout.
///
/// QĐ-D5: neu ung vien DA nop don bang chinh CV nay thi ket qua xem truoc cap nhat luon diem chinh thuc cua
/// don (theo QĐ-C2) — ung vien va HR doc cung mot con so, khong phai doi HR chay lai lo.
/// </remarks>
public sealed class PreviewScoreHandler
{
    private const int MaxOtherCvs = 10;

    private readonly IRecruitmentReader _recruitment;
    private readonly IAnonymizer _anonymizer;
    private readonly CachedScoringService _scoring;
    private readonly IAiUsageQuota _quota;
    private readonly IAiScoreRepository _scores;
    private readonly IScoringLogRepository _log;
    private readonly TimeProvider _clock;

    public PreviewScoreHandler(
        IRecruitmentReader recruitment,
        IAnonymizer anonymizer,
        CachedScoringService scoring,
        IAiUsageQuota quota,
        IAiScoreRepository scores,
        IScoringLogRepository log,
        TimeProvider clock)
    {
        _recruitment = recruitment;
        _anonymizer = anonymizer;
        _scoring = scoring;
        _quota = quota;
        _scores = scores;
        _log = log;
        _clock = clock;
    }

    public async Task<Result<ScorePreviewResponse>> HandleAsync(
        Guid candidateUserId,
        ScorePreviewRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var cv = await _recruitment.GetCvAsync(request.CvId, ct).ConfigureAwait(false);
        if (cv is null || cv.CandidateUserId != candidateUserId)
        {
            // CV cua nguoi khac tra 404 nhu khong ton tai: khong lo ra id nao co that.
            return Result.Failure<ScorePreviewResponse>(Error.NotFound("Khong tim thay CV."));
        }

        var job = await _recruitment.GetJobAsync(request.JobId, ct).ConfigureAwait(false);
        if (job is null || !job.IsAcceptingApplications)
        {
            return Result.Failure<ScorePreviewResponse>(Error.NotFound("Tin tuyen dung khong ton tai, da dong hoac da het han."));
        }

        if (string.IsNullOrWhiteSpace(cv.ExtractedText))
        {
            return Result.Failure<ScorePreviewResponse>(Error.Validation(
                "CV nay khong trich duoc chu (file scan/anh?). Hay tai len ban PDF/DOCX co chu de xem diem."));
        }

        var anonymized = await _anonymizer.AnonymizeAsync(cv.ExtractedText, cv.Owner, ct).ConfigureAwait(false);
        var jd = JobRequirementParser.Parse(job);
        var key = _scoring.KeyFor(anonymized, jd);

        var outcome = await _scoring.TryGetCachedAsync(key, ct).ConfigureAwait(false);
        if (outcome is null)
        {
            if (!await _quota.TryConsumePreviewAsync(candidateUserId, ct).ConfigureAwait(false))
            {
                return Result.Failure<ScorePreviewResponse>(Error.QuotaExceeded(
                    "Ban da dung het luot xem diem AI hom nay. Luot moi duoc cap lai luc 00:00 UTC."));
            }

            outcome = await _scoring.ScoreAndCacheAsync(key, anonymized, jd, ct).ConfigureAwait(false);
        }

        await RecordAsync(candidateUserId, request, anonymized, jd, outcome, ct).ConfigureAwait(false);

        var status = await _quota.GetStatusAsync(candidateUserId, ct).ConfigureAwait(false);
        var result = outcome.Result;

        return new ScorePreviewResponse(
            result.Score.Value,
            result.Summary,
            result.Strengths,
            result.Gaps,
            result.AdapterUsed,
            outcome.CacheHit,
            status.PreviewRemainingToday,
            FitGuidance.Evaluate(result.Score.Value, anonymized, jd),
            RequirementCheckDto.From(result.Requirements, anonymized.Text),
            await FindInOtherCvsAsync(cv, jd, result.Requirements, ct).ConfigureAwait(false));
    }

    /// <summary>
    /// Ky nang CV nay chua ghi nhung CV khac cua ung vien co ghi. Chi so tu khoa: khong goi AI, khong tru luot.
    /// </summary>
    private async Task<IReadOnlyList<OtherCvMatchDto>> FindInOtherCvsAsync(
        CvInfo current,
        JobRequirement jd,
        IReadOnlyList<RequirementCheck> checks,
        CancellationToken ct)
    {
        var skills = jd.RequiredSkills.Concat(jd.NiceToHaveSkills).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = checks
            .Where(c => c.Status != RequirementStatus.Met && skills.Contains(c.Requirement))
            .Select(c => c.Requirement)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (missing.Count == 0)
        {
            return [];
        }

        var matches = new List<OtherCvMatchDto>();
        var others = await _recruitment.ListCvsOfCandidateAsync(current.CandidateUserId, ct).ConfigureAwait(false);
        foreach (var other in others.Where(c => c.CvId != current.CvId && !string.IsNullOrWhiteSpace(c.ExtractedText)).Take(MaxOtherCvs))
        {
            var text = await _anonymizer.AnonymizeAsync(other.ExtractedText, other.Owner, ct).ConfigureAwait(false);
            var found = RequirementMatcher.Match(text, jd)
                .Where(c => c.Status == RequirementStatus.Met && missing.Contains(c.Requirement))
                .Select(c => c.Requirement)
                .ToArray();
            if (found.Length > 0)
            {
                matches.Add(new OtherCvMatchDto(other.CvId, other.Name, found));
            }
        }

        return [.. matches.OrderByDescending(m => m.Skills.Count)];
    }

    private async Task RecordAsync(
        Guid candidateUserId,
        ScorePreviewRequest request,
        AnonymizedCv cv,
        JobRequirement jd,
        ScoringOutcome outcome,
        CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var entry = ScoringLogEntry.Create(
            new ScoringContext(ScoringKind.Preview, candidateUserId, request.JobId, request.CvId, CachedScoringService.CvHash(cv)),
            outcome.Result,
            outcome.CacheHit,
            outcome.ModelVersion,
            outcome.PromptVersion,
            now);

        var applicationId = await _recruitment.FindApplicationIdAsync(request.JobId, request.CvId, ct).ConfigureAwait(false);
        var score = applicationId is { } id
            ? await _scores.GetByApplicationAsync(id, ct).ConfigureAwait(false) ?? AiScore.CreatePending(id, now)
            : null;

        if (score is not null && OfficialScore.Apply(score, outcome, CachedScoringService.InputHash(cv, jd), entry, now))
        {
            _log.Add(entry);
            await _scores.UpsertAsync(score, ct).ConfigureAwait(false); // luu diem + nhat ky cung luc
            return;
        }

        _log.Add(entry);
        await _log.SaveAsync(ct).ConfigureAwait(false);
    }
}
