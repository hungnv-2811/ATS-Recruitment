using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.SharedKernel;
using Microsoft.Extensions.Logging;

namespace ATS.Recruitment.Application.Services;

/// <summary>Dang / sua / dong tin; danh sach tin cong khai va tin cua HR.</summary>
public sealed class JobService : IJobService
{
    public const int MaxPageSize = 100;
    public const int MaxRelated = 20;

    // shortcut: chi xet tu khoa trong 100 tin dau (theo hinh thuc, dia diem, do moi) — tin cu trung tu khoa
    // hon nam ngoai nhom nay se khong duoc goi y; chuyen sang full-text cua Postgres khi so tin vuot xa muc nay.
    public const int RelatedCandidateLimit = 100;

    private readonly IJobRepository _jobs;
    private readonly IApplicationRepository _applications;
    private readonly ICandidateRepository _candidates;
    private readonly ISavedJobRepository _saved;
    private readonly IHrProfileRepository _hrProfiles;
    private readonly IFollowedHrRepository _followed;
    private readonly IFileStorage _storage;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _clock;
    private readonly ILogger<JobService> _logger;

    public JobService(
        IJobRepository jobs,
        IApplicationRepository applications,
        ICandidateRepository candidates,
        ISavedJobRepository saved,
        IHrProfileRepository hrProfiles,
        IFollowedHrRepository followed,
        IFileStorage storage,
        IUnitOfWork uow,
        TimeProvider clock,
        ILogger<JobService> logger)
    {
        _hrProfiles = hrProfiles;
        _followed = followed;
        _storage = storage;
        _logger = logger;
        _jobs = jobs;
        _applications = applications;
        _candidates = candidates;
        _saved = saved;
        _uow = uow;
        _clock = clock;
    }

    public async Task<Result<PagedResult<JobDto>>> SearchAsync(JobSearchQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        EmploymentType? employmentType = null;
        if (!string.IsNullOrWhiteSpace(query.EmploymentType))
        {
            if (!TryParseEmploymentType(query.EmploymentType, out var parsed))
            {
                return Result.Failure<PagedResult<JobDto>>(EmploymentTypeError);
            }

            employmentType = parsed;
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var (items, total) = await _jobs.SearchOpenAsync(
            new JobSearchCriteria(
                Trim(query.Search), Trim(query.Location), employmentType, page, pageSize, Job.VietnamDate(_clock.GetUtcNow())),
            ct);

        var dtos = await ToDtosAsync(items, ct);
        return new PagedResult<JobDto>(dtos, total, page, pageSize);
    }

    public async Task<Result<JobDto>> GetAsync(Guid jobId, Guid? callerUserId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);

        if (job is null || !await CanViewAsync(job, callerUserId, ct))
        {
            return Result.Failure<JobDto>(JobNotFound);
        }

        return await ToDtoAsync(job, ct);
    }

    public async Task<Result<IReadOnlyList<JobDto>>> ListMineAsync(Guid hrUserId, CancellationToken ct = default)
    {
        var jobs = await _jobs.ListByOwnerAsync(hrUserId, ct);
        return Result.Success(await ToDtosAsync(jobs, ct));
    }

    public async Task<Result<IReadOnlyList<JobDto>>> RelatedAsync(Guid jobId, Guid? callerUserId, int take, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);

        if (job is null || !await CanViewAsync(job, callerUserId, ct))
        {
            return Result.Failure<IReadOnlyList<JobDto>>(JobNotFound);
        }

        var candidates = await _jobs.ListRelatedCandidatesAsync(
            job, Job.VietnamDate(_clock.GetUtcNow()), RelatedCandidateLimit, ct);
        var related = RelatedJobs.Rank(job, candidates).Take(Math.Clamp(take, 1, MaxRelated)).ToList();
        return Result.Success(await ToDtosAsync(related, ct));
    }

    public async Task<Result<IReadOnlyList<SavedJobDto>>> ListSavedAsync(Guid candidateUserId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure<IReadOnlyList<SavedJobDto>>(Errors.CandidateProfileMissing);
        }

        var saved = await _saved.ListByCandidateAsync(candidate.Id, ct);
        var jobs = (await _jobs.GetByIdsAsync(saved.Select(s => s.JobId).ToList(), ct)).ToDictionary(j => j.Id);
        var now = _clock.GetUtcNow();
        var items = new List<SavedJobDto>();
        foreach (var entry in saved)
        {
            var job = jobs[entry.JobId]; // FK: tin da luu luon ton tai
            items.Add(new SavedJobDto(
                job.Id,
                job.Title,
                job.Location,
                job.EmploymentType.ToString(),
                job.Status.ToString(),
                job.Deadline,
                job.IsExpired(now),
                await CanViewAsync(job, candidateUserId, ct),
                entry.SavedAt,
                job.IsOpen ? ImageVersion(job) : null));
        }

        return items;
    }

    public async Task<Result> SaveAsync(Guid candidateUserId, Guid jobId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure(Errors.CandidateProfileMissing);
        }

        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null || !await CanViewAsync(job, candidateUserId, ct))
        {
            return Result.Failure(JobNotFound);
        }

        if (await _saved.GetAsync(candidate.Id, jobId, ct) is not null)
        {
            return Result.Success();
        }

        await _saved.AddAsync(new SavedJob(candidate.Id, jobId, _clock.GetUtcNow()), ct);
        try
        {
            await _uow.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException)
        {
            // Bam hai lan cung luc: dong kia da luu roi.
        }

        return Result.Success();
    }

    public async Task<Result> UnsaveAsync(Guid candidateUserId, Guid jobId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure(Errors.CandidateProfileMissing);
        }

        if (await _saved.GetAsync(candidate.Id, jobId, ct) is { } entry)
        {
            await _saved.DeleteAsync(entry, ct);
            await _uow.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result<JobHrDto>> GetHrAsync(Guid candidateUserId, Guid jobId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure<JobHrDto>(Errors.CandidateProfileMissing);
        }

        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null || !await CanViewAsync(job, candidateUserId, ct))
        {
            return Result.Failure<JobHrDto>(JobNotFound);
        }

        var hr = await _hrProfiles.GetByUserIdAsync(job.HrOwnerId, ct);
        return hr is null
            ? Result.Failure<JobHrDto>(HrNotFound)
            : new JobHrDto(hr.Id, hr.FullName, await _followed.GetAsync(candidate.Id, hr.Id, ct) is not null);
    }

    public async Task<Result<IReadOnlyList<FollowedHrDto>>> ListFollowedHrsAsync(Guid candidateUserId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure<IReadOnlyList<FollowedHrDto>>(Errors.CandidateProfileMissing);
        }

        var (followed, profiles) = await LoadFollowedAsync(candidate.Id, ct);
        // FK: HR dang theo doi luon co ho so.
        return followed.Select(f => new FollowedHrDto(f.HrProfileId, profiles[f.HrProfileId].FullName, f.FollowedAt)).ToList();
    }

    public async Task<Result<PagedResult<FollowedHrJobDto>>> ListFollowedHrJobsAsync(
        Guid candidateUserId, int page, int pageSize, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure<PagedResult<FollowedHrJobDto>>(Errors.CandidateProfileMissing);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var (_, profiles) = await LoadFollowedAsync(candidate.Id, ct);
        var hrIds = profiles.Values.ToDictionary(p => p.UserId, p => p.Id);
        var (jobs, total) = await _jobs.ListAcceptingByOwnersAsync(
            hrIds.Keys.ToList(), Job.VietnamDate(_clock.GetUtcNow()), page, pageSize, ct);
        var dtos = await ToDtosAsync(jobs, ct);
        var items = jobs.Select((job, i) => new FollowedHrJobDto(hrIds[job.HrOwnerId], dtos[i])).ToList();
        return new PagedResult<FollowedHrJobDto>(items, total, page, pageSize);
    }

    public async Task<Result> FollowHrAsync(Guid candidateUserId, Guid hrId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure(Errors.CandidateProfileMissing);
        }

        if ((await _hrProfiles.GetByIdsAsync([hrId], ct)).Count == 0)
        {
            return Result.Failure(HrNotFound);
        }

        if (await _followed.GetAsync(candidate.Id, hrId, ct) is not null)
        {
            return Result.Success();
        }

        await _followed.AddAsync(new FollowedHr(candidate.Id, hrId, _clock.GetUtcNow()), ct);
        try
        {
            await _uow.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException)
        {
            // Bam hai lan cung luc: dong kia da luu roi.
        }

        return Result.Success();
    }

    public async Task<Result> UnfollowHrAsync(Guid candidateUserId, Guid hrId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(candidateUserId, ct);
        if (candidate is null)
        {
            return Result.Failure(Errors.CandidateProfileMissing);
        }

        if (await _followed.GetAsync(candidate.Id, hrId, ct) is { } entry)
        {
            await _followed.DeleteAsync(entry, ct);
            await _uow.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result> SetImageAsync(Guid hrUserId, Guid jobId, UploadJobImageCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var owned = await GetOwnedAsync(hrUserId, jobId, ct);
        if (owned.IsFailure)
        {
            return owned;
        }

        if (command.Length > JobImage.MaxBytes)
        {
            return Result.Failure(ImageTooLarge);
        }

        using var buffer = new MemoryStream();
        await command.Content.CopyToAsync(buffer, ct);
        if (buffer.Length > JobImage.MaxBytes)
        {
            return Result.Failure(ImageTooLarge);
        }

        // Luu ban da bo EXIF/GPS, XMP, comment — khong bao gio luu file goc.
        if (JobImage.Clean(buffer.ToArray()) is not { } image)
        {
            return Result.Failure(Error.Validation("Chi chap nhan anh PNG, JPEG hoac WebP khong bi hong."));
        }

        var job = owned.Value;
        var old = job.ImagePath;
        using var cleaned = new MemoryStream(image.Content, writable: false);
        var path = await _storage.SaveAsync(cleaned, $"job.{image.Type}", ct);
        try
        {
            var set = job.SetImage(path);
            if (set.IsFailure)
            {
                await TryDeleteImageAsync(path);
                return set;
            }

            await _uow.SaveChangesAsync(ct);
        }
        catch
        {
            await TryDeleteImageAsync(path);
            throw;
        }

        if (old is not null)
        {
            await TryDeleteImageAsync(old);
        }

        return Result.Success();
    }

    public async Task<Result> RemoveImageAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default)
    {
        var owned = await GetOwnedAsync(hrUserId, jobId, ct);
        if (owned.IsFailure || owned.Value.ImagePath is not { } path)
        {
            return owned;
        }

        owned.Value.SetImage(null);
        await _uow.SaveChangesAsync(ct);
        await TryDeleteImageAsync(path);
        return Result.Success();
    }

    public async Task<Result<JobImageFile>> GetImageAsync(Guid jobId, Guid? callerUserId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null || !await CanViewAsync(job, callerUserId, ct) || job.ImagePath is not { } path)
        {
            return Result.Failure<JobImageFile>(ImageNotFound);
        }

        try
        {
            return new JobImageFile(await _storage.ReadAsync(path, ct), JobImage.ContentType(path), ImageVersion(job)!);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return Result.Failure<JobImageFile>(ImageNotFound);
        }
    }

    public async Task<Result<JobDto>> CreateAsync(Guid hrUserId, CreateJobRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!TryParseEmploymentType(request.EmploymentType, out var employmentType))
        {
            return Result.Failure<JobDto>(EmploymentTypeError);
        }

        var created = Job.Create(
            hrUserId,
            request.Title,
            request.Description,
            request.Requirements ?? string.Empty,
            request.Location ?? string.Empty,
            employmentType,
            request.Publish,
            _clock.GetUtcNow());
        if (created.IsFailure)
        {
            return Result.Failure<JobDto>(created.Error);
        }

        var terms = created.Value.SetTerms(request.Benefits, request.Deadline, _clock.GetUtcNow());
        if (terms.IsFailure)
        {
            return Result.Failure<JobDto>(terms.Error);
        }

        await _jobs.AddAsync(created.Value, ct);
        await _uow.SaveChangesAsync(ct);
        return ToDto(created.Value, 0, _clock.GetUtcNow());
    }

    public async Task<Result<JobDto>> UpdateAsync(Guid hrUserId, Guid jobId, UpdateJobRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var owned = await GetOwnedAsync(hrUserId, jobId, ct);
        if (owned.IsFailure)
        {
            return Result.Failure<JobDto>(owned.Error);
        }

        var job = owned.Value;
        var employmentType = job.EmploymentType;
        if (request.EmploymentType is not null && !TryParseEmploymentType(request.EmploymentType, out employmentType))
        {
            return Result.Failure<JobDto>(EmploymentTypeError);
        }

        var updated = job.Update(
            request.Title ?? job.Title,
            request.Description ?? job.Description,
            request.Requirements ?? job.Requirements,
            request.Location ?? job.Location,
            employmentType);
        if (updated.IsFailure)
        {
            return Result.Failure<JobDto>(updated.Error);
        }

        var terms = job.SetTerms(
            request.Benefits ?? job.Benefits,
            request.ClearDeadline ? null : request.Deadline ?? job.Deadline,
            _clock.GetUtcNow());
        if (terms.IsFailure)
        {
            return Result.Failure<JobDto>(terms.Error);
        }

        await _uow.SaveChangesAsync(ct);
        return await ToDtoAsync(job, ct);
    }

    public Task<Result> PublishAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default)
        => ChangeAsync(hrUserId, jobId, job => job.Publish(_clock.GetUtcNow()), ct);

    public Task<Result> CloseAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default)
        => ChangeAsync(hrUserId, jobId, job => job.Close(_clock.GetUtcNow()), ct);

    internal static bool TryParseEmploymentType(string? value, out EmploymentType employmentType)
        => Enum.TryParse(value?.Trim(), ignoreCase: true, out employmentType)
           && Enum.IsDefined(employmentType)
           && !int.TryParse(value, out _);

    internal static JobDto ToDto(Job job, int applicationCount, DateTimeOffset now) => new(
        job.Id,
        job.Title,
        job.Description,
        job.Requirements,
        job.Location,
        job.EmploymentType.ToString(),
        job.Status.ToString(),
        job.PostedAt,
        job.ClosedAt,
        applicationCount,
        job.Benefits,
        job.Deadline,
        job.IsExpired(now),
        ImageVersion(job));

    private static string? ImageVersion(Job job) => Path.GetFileNameWithoutExtension(job.ImagePath);

    private static readonly Error HrNotFound = Error.NotFound("Khong tim thay nha tuyen dung.");

    private static readonly Error ImageNotFound = Error.NotFound("Tin khong co anh.");

    private static readonly Error ImageTooLarge = Error.Validation("Anh vuot qua 2 MB.");

    private static readonly Error JobNotFound = Error.NotFound("Khong tim thay tin tuyen dung.");

    private static readonly Error EmploymentTypeError =
        Error.Validation("Hinh thuc lam viec phai la FullTime, PartTime, Internship hoac Contract.");

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<(IReadOnlyList<FollowedHr> Followed, Dictionary<Guid, HrProfile> Profiles)> LoadFollowedAsync(
        Guid candidateId, CancellationToken ct)
    {
        var followed = await _followed.ListByCandidateAsync(candidateId, ct);
        var profiles = await _hrProfiles.GetByIdsAsync(followed.Select(f => f.HrProfileId).ToList(), ct);
        return (followed, profiles.ToDictionary(p => p.Id));
    }

    private async Task TryDeleteImageAsync(string path)
    {
        try
        {
            await _storage.DeleteAsync(path, CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Khong xoa duoc anh tin {Path}.", path);
        }
    }

    private async Task<Result> ChangeAsync(Guid hrUserId, Guid jobId, Func<Job, Result> change, CancellationToken ct)
    {
        var owned = await GetOwnedAsync(hrUserId, jobId, ct);
        if (owned.IsFailure)
        {
            return owned;
        }

        var result = change(owned.Value);
        if (result.IsSuccess)
        {
            await _uow.SaveChangesAsync(ct);
        }

        return result;
    }

    /// <summary>
    /// Tin Open: ai cung xem. Tin chua mo / da dong: chu tin, va (chi tin da dong) ung vien da nop don.
    /// Nguoi khac thay nhu khong ton tai.
    /// </summary>
    private async Task<bool> CanViewAsync(Job job, Guid? callerUserId, CancellationToken ct)
    {
        if (job.IsOpen || job.HrOwnerId == callerUserId)
        {
            return true;
        }

        if (job.Status != JobStatus.Closed || callerUserId is not { } userId)
        {
            return false;
        }

        var candidate = await _candidates.GetByUserIdAsync(userId, ct);
        return candidate is not null && await _applications.ExistsAsync(job.Id, candidate.Id, ct);
    }

    private async Task<Result<Job>> GetOwnedAsync(Guid hrUserId, Guid jobId, CancellationToken ct)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null)
        {
            return Result.Failure<Job>(JobNotFound);
        }

        return job.HrOwnerId == hrUserId
            ? job
            : Result.Failure<Job>(Error.Forbidden("Ban khong so huu tin nay."));
    }

    private async Task<JobDto> ToDtoAsync(Job job, CancellationToken ct)
        => (await ToDtosAsync([job], ct))[0];

    private async Task<IReadOnlyList<JobDto>> ToDtosAsync(IReadOnlyList<Job> jobs, CancellationToken ct)
    {
        if (jobs.Count == 0)
        {
            return [];
        }

        var counts = await _applications.CountByJobsAsync(jobs.Select(j => j.Id).ToList(), ct);
        var now = _clock.GetUtcNow();
        return jobs.Select(j => ToDto(j, counts.GetValueOrDefault(j.Id), now)).ToList();
    }
}
