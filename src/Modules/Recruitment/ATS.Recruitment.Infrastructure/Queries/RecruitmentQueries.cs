using ATS.Persistence;
using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Domain;
using Microsoft.EntityFrameworkCore;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Infrastructure.Queries;

/// <summary>
/// Cua doc cho AiScreening (contracts.md 8.2): chi tra snapshot bat bien, AsNoTracking.
/// </summary>
internal sealed class RecruitmentQueries : IRecruitmentQueries
{
    private readonly AtsDbContext _db;
    private readonly TimeProvider _clock;
    private readonly IUserDirectory _users;

    public RecruitmentQueries(AtsDbContext db, TimeProvider clock, IUserDirectory users)
    {
        _db = db;
        _clock = clock;
        _users = users;
    }

    public async Task<ApplicationSnapshot?> GetApplicationAsync(Guid applicationId, CancellationToken ct = default)
    {
        var application = await _db.Set<JobApplication>().AsNoTracking()
            .Where(a => a.Id == applicationId)
            .Select(a => new { a.Id, a.Status, a.JobId, a.CvId, Anonymized = a.AnonymizedAt != null })
            .FirstOrDefaultAsync(ct);
        if (application is null)
        {
            return null;
        }

        var job = await GetJobAsync(application.JobId, ct);
        var cv = await GetCvAsync(application.CvId, ct);
        return job is null || cv is null
            ? null
            : new ApplicationSnapshot(
                application.Id,
                application.Status.ToString(),
                job,
                application.Anonymized ? new CvSnapshot(cv.CvId, cv.CandidateUserId, Cv.ErasedName, string.Empty) : cv);
    }

    public async Task<JobSnapshot?> GetJobAsync(Guid jobId, CancellationToken ct = default)
    {
        var job = await _db.Set<Job>().AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId, ct);
        return job is null
            ? null
            : new JobSnapshot(
                job.Id, job.HrOwnerId, job.Title, job.Description, job.Requirements, job.Status.ToString(),
                job.IsExpired(_clock.GetUtcNow()));
    }

    public async Task<CvSnapshot?> GetCvAsync(Guid cvId, CancellationToken ct = default)
    {
        var snapshot = await Snapshots(_db.Set<Cv>().AsNoTracking().Where(cv => cv.Id == cvId)).FirstOrDefaultAsync(ct);
        return snapshot is null
            ? null
            : snapshot with { OwnerEmail = await _users.GetEmailAsync(snapshot.CandidateUserId, ct) };
    }

    public async Task<IReadOnlyList<CvSnapshot>> ListCvsOfCandidateAsync(Guid candidateUserId, CancellationToken ct = default)
    {
        // CV mac dinh va moi CV khac deu can cung bo thong tin chu CV, neu khong ban an danh se lech giua cac lan cham.
        var email = await _users.GetEmailAsync(candidateUserId, ct);
        var rows = await Snapshots(
                from cv in _db.Set<Cv>().AsNoTracking()
                join c in _db.Set<Candidate>() on cv.CandidateId equals c.Id
                where c.UserId == candidateUserId
                select cv)
            .ToListAsync(ct);
        return rows.ConvertAll(r => r with { OwnerEmail = email });
    }

    private IQueryable<CvSnapshot> Snapshots(IQueryable<Cv> cvs)
        => from cv in cvs
           join c in _db.Set<Candidate>() on cv.CandidateId equals c.Id
           orderby cv.UploadedAt descending
           select new CvSnapshot(cv.Id, c.UserId, cv.Name, cv.ExtractedText, c.FullName, null, c.Phone, c.Address);

    public Task<Guid?> GetApplicationIdOfInterviewAsync(Guid interviewId, CancellationToken ct = default)
        => _db.Set<Interview>().AsNoTracking()
            .Where(i => i.Id == interviewId)
            .Select(i => (Guid?)i.ApplicationId)
            .FirstOrDefaultAsync(ct);

    public Task<Guid?> FindApplicationIdAsync(Guid jobId, Guid cvId, CancellationToken ct = default)
        => _db.Set<JobApplication>().AsNoTracking()
            .Where(a => a.JobId == jobId && a.CvId == cvId && a.AnonymizedAt == null)
            .Select(a => (Guid?)a.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListApplicationIdsByJobAsync(Guid jobId, CancellationToken ct = default)
        => await _db.Set<JobApplication>().AsNoTracking()
            .Where(a => a.JobId == jobId && a.AnonymizedAt == null)
            .OrderBy(a => a.AppliedAt)
            .Select(a => a.Id)
            .ToListAsync(ct);
}
