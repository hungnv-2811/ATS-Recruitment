using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Application.Ports;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Ports;
using ATS.SharedKernel;

namespace ATS.AiScreening.Application.Handlers;

/// <summary>Cac truy van doc cua module AI: diem cua mot don, tien do lo, han muc hom nay.</summary>
public sealed class AiScreeningQueries
{
    private readonly IRecruitmentReader _recruitment;
    private readonly IAiScoreRepository _scores;
    private readonly IScreeningJobRepository _jobs;
    private readonly IAiUsageQuota _quota;
    private readonly IScoringLogRepository _log;
    private readonly IAnonymizer _anonymizer;
    private readonly TimeProvider _clock;

    public AiScreeningQueries(
        IRecruitmentReader recruitment,
        IAiScoreRepository scores,
        IScreeningJobRepository jobs,
        IAiUsageQuota quota,
        IScoringLogRepository log,
        IAnonymizer anonymizer,
        TimeProvider clock)
    {
        _recruitment = recruitment;
        _scores = scores;
        _jobs = jobs;
        _quota = quota;
        _log = log;
        _anonymizer = anonymizer;
        _clock = clock;
    }

    /// <summary>Han muc reset luc 00:00 UTC ngay ke tiep (bo dem theo ngay UTC).</summary>
    public static DateTimeOffset NextResetUtc(DateTimeOffset now)
    {
        var utc = now.ToUniversalTime();
        return new DateTimeOffset(utc.Date.AddDays(1), TimeSpan.Zero);
    }

    public async Task<QuotaDto> GetQuotaAsync(Guid userId, CancellationToken ct = default)
    {
        var status = await _quota.GetStatusAsync(userId, ct).ConfigureAwait(false);
        return QuotaDto.From(status, NextResetUtc(_clock.GetUtcNow()));
    }

    /// <summary>HR so huu tin, hoac ung vien so huu don. Nguoi khac: 403.</summary>
    public async Task<Result<AiScoreDto>> GetAiScoreAsync(Guid userId, string? role, Guid applicationId, CancellationToken ct = default)
    {
        var application = await _recruitment.GetApplicationAsync(applicationId, ct).ConfigureAwait(false);
        if (application is null)
        {
            return Result.Failure<AiScoreDto>(Error.NotFound("Khong tim thay don ung tuyen."));
        }

        var allowed = (CallerRoles.Is(role, CallerRoles.Hr) && application.Job.HrOwnerUserId == userId)
                      || (CallerRoles.Is(role, CallerRoles.Candidate) && application.Cv.CandidateUserId == userId);
        if (!allowed)
        {
            return Result.Failure<AiScoreDto>(Error.Forbidden("Ban khong co quyen xem diem AI cua don nay."));
        }

        var score = await _scores.GetByApplicationAsync(applicationId, ct).ConfigureAwait(false);
        return score is null
            ? AiScoreDto.PendingFor(applicationId)
            : AiScoreDto.From(score, await EvidenceTextAsync(application, score, ct).ConfigureAwait(false));
    }

    /// <summary>
    /// Ban CV da an danh de cat trich dan, CHI khi no dung la ban da cham (cung InputHash). CV da xoa, tin da
    /// sua hoac bo an danh da doi thi tra null: tha khong co trich dan con hon trich nham cho.
    /// </summary>
    private async Task<string?> EvidenceTextAsync(ApplicationInfo application, AiScore score, CancellationToken ct)
    {
        if (score.RequirementChecks.Count == 0 || string.IsNullOrWhiteSpace(application.Cv.ExtractedText))
        {
            return null;
        }

        var cv = await _anonymizer.AnonymizeAsync(application.Cv.ExtractedText, application.Cv.Owner, ct).ConfigureAwait(false);
        return CachedScoringService.InputHash(cv, JobRequirementParser.Parse(application.Job)) == score.InputHash ? cv.Text : null;
    }

    /// <summary>Chi HR da khoi chay lo moi xem duoc; nguoi khac nhan 404 (khong lo id).</summary>
    public async Task<Result<ScreeningJobDto>> GetScreeningJobAsync(Guid hrUserId, Guid screeningJobId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(screeningJobId, ct).ConfigureAwait(false);
        return job is null || job.StartedByHrId != hrUserId
            ? Result.Failure<ScreeningJobDto>(Error.NotFound("Khong tim thay lo sang loc."))
            : ScreeningJobDto.From(job);
    }

    public async Task<Result<ScreeningJobDto>> GetLatestScreeningJobAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default)
    {
        var posting = await _recruitment.GetJobAsync(jobId, ct).ConfigureAwait(false);
        if (posting is null)
        {
            return Result.Failure<ScreeningJobDto>(Error.NotFound("Khong tim thay tin tuyen dung."));
        }

        if (posting.HrOwnerUserId != hrUserId)
        {
            return Result.Failure<ScreeningJobDto>(Error.Forbidden("Chi HR so huu tin moi xem duoc tien do sang loc."));
        }

        var latest = await _jobs.GetLatestByJobAsync(jobId, ct).ConfigureAwait(false);
        return latest is null
            ? Result.Failure<ScreeningJobDto>(Error.NotFound("Tin nay chua chay sang loc lan nao."))
            : ScreeningJobDto.From(latest);
    }

    /// <summary>
    /// FR-19: nhat ky cham cua mot tin. Chi HR chu tin va Admin (QĐ-D6). Khong tra id ung vien: luot xem
    /// truoc cua nguoi CHUA nop don khong phai viec cua HR.
    /// </summary>
    public async Task<Result<ScoringLogPage>> ListScoringLogAsync(
        Guid userId,
        string? role,
        Guid jobId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var posting = await _recruitment.GetJobAsync(jobId, ct).ConfigureAwait(false);
        if (posting is null)
        {
            return Result.Failure<ScoringLogPage>(Error.NotFound("Khong tim thay tin tuyen dung."));
        }

        var allowed = CallerRoles.Is(role, CallerRoles.Admin)
                      || (CallerRoles.Is(role, CallerRoles.Hr) && posting.HrOwnerUserId == userId);
        if (!allowed)
        {
            return Result.Failure<ScoringLogPage>(Error.Forbidden("Chi HR so huu tin va quan tri vien xem duoc nhat ky cham."));
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var (items, total) = await _log.ListByJobAsync(jobId, page, pageSize, ct).ConfigureAwait(false);
        return new ScoringLogPage([.. items.Select(ScoringLogDto.From)], total, page, pageSize);
    }
}
