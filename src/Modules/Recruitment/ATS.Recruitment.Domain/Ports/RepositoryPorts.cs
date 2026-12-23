namespace ATS.Recruitment.Domain.Ports;

// Repository cua Recruitment (contracts.md 2.1, ban chot o muc 8.4).
// Entity tra ve tu Get*/List* (khong ghi "AsNoTracking") duoc EF theo doi: sua bang hanh vi cua
// entity roi goi IUnitOfWork.SaveChangesAsync — khong co phuong thuc Update rieng.
// Khong tra IQueryable (contracts.md muc 7).

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Job>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Tin Open chua qua han, loc + phan trang, moi nhat truoc.</summary>
    Task<(IReadOnlyList<Job> Items, int Total)> SearchOpenAsync(JobSearchCriteria criteria, CancellationToken ct = default);

    /// <summary>
    /// Ung vien cho goi y lien quan: toi da <paramref name="limit"/> tin Open chua qua han, KHAC
    /// <paramref name="current"/>; cung hinh thuc truoc, roi cung dia diem, roi moi hon.
    /// </summary>
    Task<IReadOnlyList<Job>> ListRelatedCandidatesAsync(Job current, DateOnly today, int limit, CancellationToken ct = default);

    /// <summary>Tin Open chua qua han cua cac HR nay, moi nhat truoc, phan trang.</summary>
    Task<(IReadOnlyList<Job> Items, int Total)> ListAcceptingByOwnersAsync(
        IReadOnlyCollection<Guid> hrOwnerIds, DateOnly today, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Moi tin cua mot HR, moi trang thai.</summary>
    Task<IReadOnlyList<Job>> ListByOwnerAsync(Guid hrOwnerId, CancellationToken ct = default);

    Task AddAsync(Job job, CancellationToken ct = default);
}

/// <param name="Search">Tim trong tieu de / mo ta / yeu cau (khong phan biet hoa thuong).</param>
/// <param name="Today">Ngay hien tai theo gio Viet Nam — tin co han truoc ngay nay khong liet ke.</param>
public sealed record JobSearchCriteria(
    string? Search,
    string? Location,
    EmploymentType? EmploymentType,
    int Page,
    int PageSize,
    DateOnly Today);

public interface ISavedJobRepository
{
    Task<SavedJob?> GetAsync(Guid candidateId, Guid jobId, CancellationToken ct = default);

    /// <summary>Luu gan nhat truoc.</summary>
    Task<IReadOnlyList<SavedJob>> ListByCandidateAsync(Guid candidateId, CancellationToken ct = default);

    Task AddAsync(SavedJob savedJob, CancellationToken ct = default);

    Task DeleteAsync(SavedJob savedJob, CancellationToken ct = default);
}

public interface IFollowedHrRepository
{
    Task<FollowedHr?> GetAsync(Guid candidateId, Guid hrProfileId, CancellationToken ct = default);

    /// <summary>Theo doi gan nhat truoc.</summary>
    Task<IReadOnlyList<FollowedHr>> ListByCandidateAsync(Guid candidateId, CancellationToken ct = default);

    Task AddAsync(FollowedHr followed, CancellationToken ct = default);

    Task DeleteAsync(FollowedHr followed, CancellationToken ct = default);
}

public interface ICandidateRepository
{
    Task<Candidate?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    Task<Candidate?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Candidate>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    Task AddAsync(Candidate candidate, CancellationToken ct = default);
}

public interface IHrProfileRepository
{
    Task<HrProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<HrProfile>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    Task AddAsync(HrProfile profile, CancellationToken ct = default);
}

public interface ICvRepository
{
    Task<Cv?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Chi id va ten — danh sach khong duoc keo toan van CV (NFR-09).</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    Task<IReadOnlyList<Cv>> ListByCandidateAsync(Guid candidateId, CancellationToken ct = default);

    Task AddAsync(Cv cv, CancellationToken ct = default);

    Task DeleteAsync(Cv cv, CancellationToken ct = default);
}

public interface IApplicationRepository
{
    Task<Application?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Application>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Khoa cua moi don trong mot tin — du de xep hang, khong keo noi dung nao.</summary>
    Task<IReadOnlyList<ApplicationKey>> ListKeysByJobAsync(Guid jobId, ApplicationStatus? status = null, CancellationToken ct = default);

    /// <summary>Dong hien thi cua mot TRANG danh sach xep hang: ten ung vien, ten CV, khong co toan van CV.</summary>
    Task<IReadOnlyList<ApplicationRow>> GetRowsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Don Tu choi truoc moc nay va chua an danh (duoc theo doi) — UC-13.</summary>
    Task<IReadOnlyList<Application>> ListRejectedBeforeAsync(DateTimeOffset rejectedBefore, CancellationToken ct = default);

    /// <summary>CV con duoc mot don CHUA an danh nao khac dung khong, bo qua cac don trong <paramref name="excludedIds"/>.</summary>
    Task<bool> AnyActiveUsingCvAsync(Guid cvId, IReadOnlyCollection<Guid> excludedIds, CancellationToken ct = default);

    Task<IReadOnlyList<Application>> ListByCandidateAsync(Guid candidateId, CancellationToken ct = default);

    Task<bool> ExistsAsync(Guid jobId, Guid candidateId, CancellationToken ct = default);

    /// <summary>CV nay da duoc dung de nop don nao chua (chan xoa CV).</summary>
    Task<bool> AnyUsingCvAsync(Guid cvId, CancellationToken ct = default);

    /// <summary>So don theo tin (tin khong co don thi khong co trong ket qua).</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByJobsAsync(IReadOnlyCollection<Guid> jobIds, CancellationToken ct = default);

    Task AddAsync(Application application, CancellationToken ct = default);
}

public sealed record ApplicationKey(Guid Id, DateTimeOffset AppliedAt);

public sealed record ApplicationRow(
    Guid Id,
    string CandidateName,
    Guid CvId,
    string CvName,
    ApplicationStatus Status,
    DateTimeOffset AppliedAt,
    bool IsAnonymized);

public interface IInterviewRepository
{
    Task<Interview?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Interview>> ListByApplicationAsync(Guid applicationId, CancellationToken ct = default);

    /// <summary>Buoi Scheduled tu <paramref name="since"/> tro di, cua cac tin do HR so huu.</summary>
    Task<IReadOnlyList<Interview>> ListUpcomingForHrAsync(Guid hrOwnerId, DateTimeOffset since, CancellationToken ct = default);

    Task AddAsync(Interview interview, CancellationToken ct = default);
}

public interface IEvaluationRepository
{
    Task<IReadOnlyList<Evaluation>> ListByInterviewsAsync(IReadOnlyCollection<Guid> interviewIds, CancellationToken ct = default);

    Task<bool> ExistsForInterviewAsync(Guid interviewId, CancellationToken ct = default);

    Task AddAsync(Evaluation evaluation, CancellationToken ct = default);
}
