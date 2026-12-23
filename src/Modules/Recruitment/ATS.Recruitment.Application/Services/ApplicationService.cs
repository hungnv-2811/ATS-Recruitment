using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.SharedKernel;
using Microsoft.Extensions.Logging;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Application.Services;

/// <summary>Nop don (UC-02), lich su ung tuyen, danh sach xep hang cho HR, chuyen trang thai.</summary>
public sealed class ApplicationService : IApplicationService
{
    /// <summary>Gia tri ScreeningStatus khi AiScreening chua co ban ghi nao cho don (RB9).</summary>
    public const string PendingScreeningStatus = "Pending";

    /// <summary>Ten HR thay o ho so da an danh (UC-13).</summary>
    public const string AnonymizedName = "Ứng viên đã hết hạn lưu trữ";

    // Khong dung Cv.ErasedName: CV mac dinh van con file, chi HR mat quyen xem.
    public const string AnonymizedCvName = "CV đã hết hạn lưu trữ";

    private readonly IApplicationRepository _applications;
    private readonly IJobRepository _jobs;
    private readonly ICandidateRepository _candidates;
    private readonly ICvRepository _cvs;
    private readonly IFileStorage _storage;
    private readonly IApplicationScreeningTrigger _screening;
    private readonly IApplicationScoreReader _scores;
    private readonly IUserDirectory _userDirectory;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _clock;
    private readonly ILogger<ApplicationService> _logger;
    private readonly ApplicationAccess _access;

    public ApplicationService(
        IApplicationRepository applications,
        IJobRepository jobs,
        ICandidateRepository candidates,
        ICvRepository cvs,
        IFileStorage storage,
        IApplicationScreeningTrigger screening,
        IApplicationScoreReader scores,
        IUserDirectory userDirectory,
        IUnitOfWork uow,
        TimeProvider clock,
        ILogger<ApplicationService> logger)
    {
        _applications = applications;
        _jobs = jobs;
        _candidates = candidates;
        _cvs = cvs;
        _storage = storage;
        _screening = screening;
        _scores = scores;
        _userDirectory = userDirectory;
        _uow = uow;
        _clock = clock;
        _logger = logger;
        _access = new ApplicationAccess(applications, jobs, candidates);
    }

    public async Task<Result<ApplicationDto>> ApplyAsync(Guid candidateUserId, ApplyRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure<ApplicationDto>(Errors.CandidateProfileMissing);
        }

        // Rang buoc 1 (database-design muc 3): CV phai thuoc dung ung vien nop don.
        var cv = await _cvs.GetByIdAsync(request.CvId, ct);
        if (cv is null || cv.CandidateId != candidate.Id || cv.IsErased)
        {
            return Result.Failure<ApplicationDto>(Error.NotFound("Khong tim thay CV."));
        }

        if (!cv.HasConsent)
        {
            return Result.Failure<ApplicationDto>(Error.Validation(
                "CV nay chua co dong y xu ly du lieu. Vao \"CV cua toi\" de dong y roi nop lai."));
        }

        var job = await _jobs.GetByIdAsync(request.JobId, ct);
        if (job is null)
        {
            return Result.Failure<ApplicationDto>(Error.NotFound("Khong tim thay tin tuyen dung."));
        }

        if (!job.IsAcceptingApplications(_clock.GetUtcNow()))
        {
            return Result.Failure<ApplicationDto>(Error.Validation("Tin nay khong con nhan ho so."));
        }

        if (await _applications.ExistsAsync(job.Id, candidate.Id, ct))
        {
            return Result.Failure<ApplicationDto>(Error.Conflict("Ban da nop don vao tin nay."));
        }

        var application = JobApplication.Submit(job.Id, candidate.Id, cv.Id, _clock.GetUtcNow(), request.KeepForFuture);
        await _applications.AddAsync(application, ct);
        try
        {
            await _uow.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException)
        {
            // Hai request nop CUNG luc deu qua ExistsAsync o tren; unique (job_id, candidate_id)
            // trong database chan request thu hai. Tra 409 nhu nop trung binh thuong, khong 500.
            return Result.Failure<ApplicationDto>(Error.Conflict("Ban da nop don vao tin nay."));
        }

        // Don DA duoc luu. Nho AiScreening cham la viec phu: loi o day (Redis sap...) KHONG duoc
        // lam hong viec nop don — don van hien voi ScreeningStatus "Pending" (RB9).
        try
        {
            await _screening.RequestScreeningAsync(application.Id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Khong yeu cau duoc cham AI cho don {ApplicationId}.", application.Id);
        }

        return ToDto(application, job, cv, score: null);
    }

    public async Task<Result<IReadOnlyList<ApplicationDto>>> ListMineAsync(Guid candidateUserId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure<IReadOnlyList<ApplicationDto>>(Errors.CandidateProfileMissing);
        }

        var applications = await _applications.ListByCandidateAsync(candidate.Id, ct);
        if (applications.Count == 0)
        {
            return Result.Success<IReadOnlyList<ApplicationDto>>([]);
        }

        var jobs = (await _jobs.GetByIdsAsync(applications.Select(a => a.JobId).Distinct().ToList(), ct)).ToDictionary(j => j.Id);
        var cvs = (await _cvs.GetByIdsAsync(applications.Select(a => a.CvId).Distinct().ToList(), ct)).ToDictionary(c => c.Id);
        var scores = await ReadScoresAsync(applications, ct);

        IReadOnlyList<ApplicationDto> dtos = applications
            .OrderByDescending(a => a.AppliedAt)
            .Select(a => ToDto(a, jobs.GetValueOrDefault(a.JobId), cvs.GetValueOrDefault(a.CvId), scores.GetValueOrDefault(a.Id)))
            .ToList();
        return Result.Success(dtos);
    }

    public async Task<Result<IReadOnlyList<RankedApplicationDto>>> ListForJobAsync(Guid hrUserId, Guid jobId, string? status, CancellationToken ct = default)
    {
        ApplicationStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TryParseStatus(status, out var parsed))
            {
                return Result.Failure<IReadOnlyList<RankedApplicationDto>>(StatusError);
            }

            statusFilter = parsed;
        }

        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null)
        {
            return Result.Failure<IReadOnlyList<RankedApplicationDto>>(Error.NotFound("Khong tim thay tin tuyen dung."));
        }

        if (job.HrOwnerId != hrUserId)
        {
            return Result.Failure<IReadOnlyList<RankedApplicationDto>>(Error.Forbidden("Ban khong so huu tin nay."));
        }

        var applications = await _applications.ListByJobAsync(jobId, statusFilter, ct);
        if (applications.Count == 0)
        {
            return Result.Success<IReadOnlyList<RankedApplicationDto>>([]);
        }

        var candidates = (await _candidates.GetByIdsAsync(applications.Select(a => a.CandidateId).Distinct().ToList(), ct)).ToDictionary(c => c.Id);
        var cvs = (await _cvs.GetByIdsAsync(applications.Select(a => a.CvId).Distinct().ToList(), ct)).ToDictionary(c => c.Id);
        var scores = await ReadScoresAsync(applications, ct);

        // Diem giam dan, don chua cham / Failed (Score null) o CUOI nhung VAN hien (RB9).
        IReadOnlyList<RankedApplicationDto> ranked = applications
            .Select(a =>
            {
                var score = scores.GetValueOrDefault(a.Id);
                return new RankedApplicationDto(
                    a.Id,
                    a.IsAnonymized ? AnonymizedName : candidates.GetValueOrDefault(a.CandidateId)?.FullName ?? string.Empty,
                    a.CvId,
                    a.IsAnonymized ? AnonymizedCvName : cvs.GetValueOrDefault(a.CvId)?.Name ?? string.Empty,
                    a.Status.ToString(),
                    a.AppliedAt,
                    score?.Score,
                    score?.Summary,
                    score?.AdapterUsed,
                    score?.ScreeningStatus ?? PendingScreeningStatus,
                    a.IsAnonymized);
            })
            .OrderBy(r => r.AiScore is null)
            .ThenByDescending(r => r.AiScore)
            .ThenBy(r => r.AppliedAt)
            .ToList();
        return Result.Success(ranked);
    }

    public async Task<Result<ApplicationDetailDto>> GetDetailAsync(Guid callerUserId, Guid applicationId, CancellationToken ct = default)
    {
        var access = await _access.LoadAsync(callerUserId, applicationId, hrOwnerOnly: false, ct);
        if (access.IsFailure)
        {
            return Result.Failure<ApplicationDetailDto>(access.Error);
        }

        var (application, job, candidate, isHrOwner) = access.Value;
        // Ung vien van thay du lieu cua chinh minh; chi HR mat quyen doc sau khi het han luu tru.
        var hidden = isHrOwner && application.IsAnonymized;
        var cv = await _cvs.GetByIdAsync(application.CvId, ct);
        var score = (await ReadScoresAsync([application], ct)).GetValueOrDefault(application.Id);
        var email = hidden ? null : await _userDirectory.GetEmailAsync(candidate.UserId, ct);
        var lastActive = isHrOwner && !hidden ? await CandidateLastActiveAtAsync(candidate.Id, ct) : null;

        return new ApplicationDetailDto(
            application.Id,
            job.Id,
            job.Title,
            hidden ? AnonymizedName : candidate.FullName,
            email,
            application.CvId,
            hidden ? AnonymizedCvName : cv?.Name ?? string.Empty,
            application.Status.ToString(),
            isHrOwner ? application.HrNote : null,
            application.AppliedAt,
            application.UpdatedAt,
            score?.Score,
            score?.Summary,
            score?.AdapterUsed,
            score?.ScreeningStatus ?? PendingScreeningStatus,
            lastActive,
            isHrOwner && !hidden ? CandidateActivity.IsRecentlyActive(lastActive, _clock.GetUtcNow()) : null,
            application.IsAnonymized);
    }

    private async Task<DateTimeOffset?> CandidateLastActiveAtAsync(Guid candidateId, CancellationToken ct)
    {
        var applications = await _applications.ListByCandidateAsync(candidateId, ct);
        var cvs = await _cvs.ListByCandidateAsync(candidateId, ct);
        return CandidateActivity.LastActiveAt(
            applications.Select(a => a.AppliedAt),
            cvs.Select(c => c.UploadedAt));
    }

    public async Task<Result<CvFile>> GetCvFileAsync(Guid callerUserId, Guid applicationId, CancellationToken ct = default)
    {
        var access = await _access.LoadAsync(callerUserId, applicationId, hrOwnerOnly: false, ct);
        if (access.IsFailure)
        {
            return Result.Failure<CvFile>(access.Error);
        }

        if (access.Value is { IsHrOwner: true, Application.IsAnonymized: true })
        {
            return Result.Failure<CvFile>(Error.NotFound("Ho so da het thoi han luu tru, khong con xem duoc CV."));
        }

        var cv = await _cvs.GetByIdAsync(access.Value.Application.CvId, ct);
        if (cv is null)
        {
            return Result.Failure<CvFile>(Error.NotFound("Khong tim thay CV."));
        }

        return await CvFiles.OpenAsync(_storage, cv, ct);
    }

    public async Task<Result> ChangeStatusAsync(Guid hrUserId, Guid applicationId, ChangeStatusRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!TryParseStatus(request.Status, out var target))
        {
            return Result.Failure(StatusError);
        }

        var access = await _access.LoadAsync(hrUserId, applicationId, hrOwnerOnly: true, ct);
        if (access.IsFailure)
        {
            return access;
        }

        var changed = access.Value.Application.ChangeStatus(target, request.Note, _clock.GetUtcNow());
        if (changed.IsFailure)
        {
            return changed;
        }

        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> WithdrawKeepConsentAsync(Guid candidateUserId, Guid applicationId, CancellationToken ct = default)
    {
        var access = await _access.LoadAsync(candidateUserId, applicationId, hrOwnerOnly: false, ct);
        if (access.IsFailure)
        {
            return access;
        }

        // Chi ung vien chu don: HR chu tin khong duoc rut thay.
        if (access.Value.Candidate.UserId != candidateUserId)
        {
            return Result.Failure(Errors.ApplicationNotFound);
        }

        access.Value.Application.WithdrawKeepConsent(_clock.GetUtcNow());
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static readonly Error StatusError =
        Error.Validation("Trang thai phai la Applied, Screening, Interview, Hired hoac Rejected.");

    private static bool TryParseStatus(string? value, out ApplicationStatus status)
        => Enum.TryParse(value?.Trim(), ignoreCase: true, out status)
           && Enum.IsDefined(status)
           && !int.TryParse(value, out _);

    private static ApplicationDto ToDto(JobApplication a, Job? job, Cv? cv, ApplicationAiScore? score) => new(
        a.Id,
        a.JobId,
        job?.Title ?? string.Empty,
        a.CvId,
        cv?.Name ?? string.Empty,
        a.Status.ToString(),
        a.AppliedAt,
        score?.Score,
        score?.Summary,
        score?.AdapterUsed,
        score?.ScreeningStatus ?? PendingScreeningStatus,
        a.ConsentsToKeep);

    private async Task<IReadOnlyDictionary<Guid, ApplicationAiScore>> ReadScoresAsync(IReadOnlyList<JobApplication> applications, CancellationToken ct)
    {
        try
        {
            return await _scores.GetScoresAsync(applications.Select(a => a.Id).ToList(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Thieu diem AI khong bao gio chan HR/ung vien xem don (RB9): coi nhu tat ca "Pending".
            _logger.LogWarning(ex, "Khong doc duoc diem AI; hien danh sach khong diem.");
            return new Dictionary<Guid, ApplicationAiScore>();
        }
    }
}
