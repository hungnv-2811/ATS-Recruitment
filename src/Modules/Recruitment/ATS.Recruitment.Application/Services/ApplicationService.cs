using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.SharedKernel;
using ATS.SharedKernel.Ports;
using Microsoft.Extensions.Logging;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Application.Services;

/// <summary>Nop don (UC-02), lich su ung tuyen, danh sach xep hang cho HR, chuyen trang thai.</summary>
public sealed class ApplicationService : IApplicationService
{
    /// <summary>Gia tri ScreeningStatus khi AiScreening chua co ban ghi nao cho don (RB9).</summary>
    public const string PendingScreeningStatus = "Pending";

    public const int MaxPageSize = 200;

    /// <summary>Ten hien cho HR khi ho so da het thoi han luu tru (UC-13).</summary>
    public const string AnonymizedCandidateName = "Hồ sơ đã ẩn danh";

    private readonly IApplicationRepository _applications;
    private readonly IJobRepository _jobs;
    private readonly ICandidateRepository _candidates;
    private readonly ICvRepository _cvs;
    private readonly IFileStorage _storage;
    private readonly IApplicationScreeningTrigger _screening;
    private readonly IApplicationScoreReader _scores;
    private readonly IUserDirectory _userDirectory;
    private readonly IEmailSender _email;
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
        IEmailSender email,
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
        _email = email;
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
        if (cv is null || cv.CandidateId != candidate.Id)
        {
            return Result.Failure<ApplicationDto>(Error.NotFound("Khong tim thay CV."));
        }

        var job = await _jobs.GetByIdAsync(request.JobId, ct);
        if (job is null)
        {
            return Result.Failure<ApplicationDto>(Error.NotFound("Khong tim thay tin tuyen dung."));
        }

        if (!job.IsOpen)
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

        return ToDto(application, job, cv.Name, score: null);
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
        var cvNames = await _cvs.GetNamesByIdsAsync(applications.Select(a => a.CvId).Distinct().ToList(), ct);
        var scores = await ReadScoresAsync(applications.Select(a => a.Id).ToList(), ct);

        IReadOnlyList<ApplicationDto> dtos = applications
            .OrderByDescending(a => a.AppliedAt)
            .Select(a => ToDto(a, jobs.GetValueOrDefault(a.JobId), cvNames.GetValueOrDefault(a.CvId), scores.GetValueOrDefault(a.Id)))
            .ToList();
        return Result.Success(dtos);
    }

    public async Task<Result<PagedResult<RankedApplicationDto>>> ListForJobAsync(
        Guid hrUserId,
        Guid jobId,
        string? status,
        int page = 1,
        int pageSize = 50,
        CancellationToken ct = default)
    {
        ApplicationStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TryParseStatus(status, out var parsed))
            {
                return Result.Failure<PagedResult<RankedApplicationDto>>(StatusError);
            }

            statusFilter = parsed;
        }

        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null)
        {
            return Result.Failure<PagedResult<RankedApplicationDto>>(Error.NotFound("Khong tim thay tin tuyen dung."));
        }

        if (job.HrOwnerId != hrUserId)
        {
            return Result.Failure<PagedResult<RankedApplicationDto>>(Error.Forbidden("Ban khong so huu tin nay."));
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        // Xep hang tren KHOA nhe cua moi don (id, diem, bac), roi chi nap noi dung hien thi cua mot trang:
        // 5.000 don khong keo toan van CV nao (NFR-09, ra-soat S4).
        var keys = await _applications.ListKeysByJobAsync(jobId, statusFilter, ct);
        var ranks = await ReadRankKeysAsync(keys.Select(k => k.Id).ToList(), ct);
        var pageIds = keys
            .OrderByDescending(k => ranks.GetValueOrDefault(k.Id)?.Tier ?? 0)
            .ThenByDescending(k => ranks.GetValueOrDefault(k.Id)?.Score ?? -1)
            .ThenBy(k => k.AppliedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(k => k.Id)
            .ToList();
        if (pageIds.Count == 0)
        {
            return new PagedResult<RankedApplicationDto>([], keys.Count, page, pageSize);
        }

        var rows = (await _applications.GetRowsAsync(pageIds, ct)).ToDictionary(r => r.Id);
        var scores = await ReadScoresAsync(pageIds, ct);
        var items = pageIds
            .Where(rows.ContainsKey)
            .Select(id => ToRankedDto(rows[id], scores.GetValueOrDefault(id)))
            .ToList();
        return new PagedResult<RankedApplicationDto>(items, keys.Count, page, pageSize);
    }

    public async Task<Result> WithdrawKeepConsentAsync(Guid candidateUserId, Guid applicationId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        var application = await _applications.GetByIdAsync(applicationId, ct);
        if (candidate is null || application is null || application.CandidateId != candidate.Id)
        {
            return Result.Failure(Errors.ApplicationNotFound);
        }

        application.WithdrawKeepConsent(_clock.GetUtcNow());
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<ApplicationDetailDto>> GetDetailAsync(Guid callerUserId, Guid applicationId, CancellationToken ct = default)
    {
        var access = await _access.LoadAsync(callerUserId, applicationId, hrOwnerOnly: false, ct);
        if (access.IsFailure)
        {
            return Result.Failure<ApplicationDetailDto>(access.Error);
        }

        var (application, job, candidate, isHrOwner) = access.Value;
        var hidden = isHrOwner && application.IsAnonymized;
        if (isHrOwner && application.MarkViewed(_clock.GetUtcNow()))
        {
            await _uow.SaveChangesAsync(ct);
        }

        var cv = await _cvs.GetByIdAsync(application.CvId, ct);
        var score = (await ReadScoresAsync([application.Id], ct)).GetValueOrDefault(application.Id);
        var email = hidden ? null : await _userDirectory.GetEmailAsync(candidate.UserId, ct);
        var lastActive = isHrOwner && !hidden ? await CandidateLastActiveAtAsync(candidate.Id, ct) : null;

        return new ApplicationDetailDto(
            application.Id,
            job.Id,
            job.Title,
            hidden ? AnonymizedCandidateName : candidate.FullName,
            email,
            application.CvId,
            hidden ? Cv.ErasedName : cv?.Name ?? string.Empty,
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
            application.IsAnonymized,
            application.RejectionReason?.ToString(),
            isHrOwner ? application.ResultEmailSentAt : null);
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
            return Result.Failure<CvFile>(Error.NotFound("Ho so da het thoi han luu tru va duoc an danh."));
        }

        var cv = await _cvs.GetByIdAsync(access.Value.Application.CvId, ct);
        if (cv is null)
        {
            return Result.Failure<CvFile>(Error.NotFound("Khong tim thay CV."));
        }

        if (cv.IsErased)
        {
            return Result.Failure<CvFile>(Error.NotFound("Ung vien da xoa CV nay theo yeu cau xoa du lieu ca nhan."));
        }

        Stream content;
        try
        {
            content = await _storage.ReadAsync(cv.FilePath, ct);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return Result.Failure<CvFile>(Error.NotFound("File CV khong con tren may chu."));
        }

        var contentType = cv.FileType == "pdf"
            ? "application/pdf"
            : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
        return new CvFile(content, contentType, $"{SafeFileName(cv.Name)}.{cv.FileType}");
    }

    public async Task<Result> ChangeStatusAsync(Guid hrUserId, Guid applicationId, ChangeStatusRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!TryParseStatus(request.Status, out var target))
        {
            return Result.Failure(StatusError);
        }

        RejectionReason? reason = null;
        if (!string.IsNullOrWhiteSpace(request.RejectionReason))
        {
            if (!TryParseName<RejectionReason>(request.RejectionReason, out var parsed))
            {
                return Result.Failure(Error.Validation(
                    "Ly do phai la MissingSkills, InsufficientExperience, PositionFilled, LocationOrSchedule hoac Other."));
            }

            reason = parsed;
        }

        var access = await _access.LoadAsync(hrUserId, applicationId, hrOwnerOnly: true, ct);
        if (access.IsFailure)
        {
            return access;
        }

        var application = access.Value.Application;
        var changed = application.ChangeStatus(target, request.Note, _clock.GetUtcNow(), reason);
        if (changed.IsFailure)
        {
            return changed;
        }

        // Luu TRUOC, gui email SAU va ngoai transaction — nhu loi moi phong van (UC-04).
        await _uow.SaveChangesAsync(ct);
        if (request.NotifyCandidate && application.IsFinal)
        {
            await TrySendResultEmailAsync(access.Value, ct);
        }

        return Result.Success();
    }

    public async Task<Result> SendResultEmailAsync(Guid hrUserId, Guid applicationId, CancellationToken ct = default)
    {
        var access = await _access.LoadAsync(hrUserId, applicationId, hrOwnerOnly: true, ct);
        if (access.IsFailure)
        {
            return access;
        }

        var application = access.Value.Application;
        if (!application.IsFinal || application.IsAnonymized)
        {
            return Result.Failure(Error.Validation("Chi gui ket qua cho don da Hired hoac Rejected va chua bi an danh."));
        }

        if (application.ResultEmailSentAt is not null)
        {
            return Result.Failure(Error.Conflict("Email ket qua cua don nay da duoc gui."));
        }

        return await TrySendResultEmailAsync(access.Value, ct)
            ? Result.Success()
            : Result.Failure(Error.External("Khong gui duoc email ket qua. Thu lai sau."));
    }

    private async Task<bool> TrySendResultEmailAsync(ApplicationContext context, CancellationToken ct)
    {
        var (application, job, candidate, _) = context;
        try
        {
            var to = await _userDirectory.GetEmailAsync(candidate.UserId, ct);
            if (string.IsNullOrWhiteSpace(to) || candidate.FullName == Candidate.ErasedFullName)
            {
                _logger.LogWarning("Don {ApplicationId}: ung vien khong con email, khong gui ket qua.", application.Id);
                return false;
            }

            await _email.SendAsync(ResultEmail.Build(to, candidate.FullName, job.Title, application.Status, application.RejectionReason), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Gui email ket qua cua don {ApplicationId} that bai.", application.Id);
            return false;
        }

        application.MarkResultEmailSent(_clock.GetUtcNow());
        await _uow.SaveChangesAsync(ct);
        return true;
    }

    private static readonly Error StatusError =
        Error.Validation("Trang thai phai la Applied, Screening, Interview, Hired hoac Rejected.");

    private static bool TryParseStatus(string? value, out ApplicationStatus status) => TryParseName(value, out status);

    /// <summary>Chi nhan TEN enum, khong nhan so.</summary>
    private static bool TryParseName<T>(string? value, out T parsed)
        where T : struct, Enum
        => Enum.TryParse(value?.Trim(), ignoreCase: true, out parsed)
           && Enum.IsDefined(parsed)
           && !int.TryParse(value, out _);

    private static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) || ch == '"' ? '_' : ch).ToArray()).Trim();
        return cleaned.Length == 0 ? "cv" : cleaned;
    }

    private static ApplicationDto ToDto(JobApplication a, Job? job, string? cvName, ApplicationAiScore? score) => new(
        a.Id,
        a.JobId,
        job?.Title ?? string.Empty,
        a.CvId,
        cvName ?? string.Empty,
        a.Status.ToString(),
        a.AppliedAt,
        score?.Score,
        score?.Summary,
        score?.AdapterUsed,
        score?.ScreeningStatus ?? PendingScreeningStatus,
        a.ConsentsToKeep,
        a.FirstViewedAt,
        a.RejectionReason?.ToString());

    private static RankedApplicationDto ToRankedDto(ApplicationRow row, ApplicationAiScore? score) => new(
        row.Id,
        row.IsAnonymized ? AnonymizedCandidateName : row.CandidateName,
        row.CvId,
        row.IsAnonymized ? Cv.ErasedName : row.CvName,
        row.Status.ToString(),
        row.AppliedAt,
        score?.Score,
        score?.Summary,
        score?.AdapterUsed,
        score?.ScreeningStatus ?? PendingScreeningStatus,
        row.IsAnonymized);

    private async Task<IReadOnlyDictionary<Guid, ApplicationRankKey>> ReadRankKeysAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        try
        {
            return await _scores.GetRankKeysAsync(ids, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Khong doc duoc diem AI de xep hang; xep theo thoi diem nop.");
            return new Dictionary<Guid, ApplicationRankKey>();
        }
    }

    private async Task<IReadOnlyDictionary<Guid, ApplicationAiScore>> ReadScoresAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        try
        {
            return await _scores.GetScoresAsync(ids, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Thieu diem AI khong bao gio chan HR/ung vien xem don (RB9): coi nhu tat ca "Pending".
            _logger.LogWarning(ex, "Khong doc duoc diem AI; hien danh sach khong diem.");
            return new Dictionary<Guid, ApplicationAiScore>();
        }
    }
}
