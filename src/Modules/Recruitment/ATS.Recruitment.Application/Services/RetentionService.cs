using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.SharedKernel;

namespace ATS.Recruitment.Application.Services;

/// <summary>
/// UC-13 / FR-21: an danh ho so Tu choi het thoi han luu tru (Luat BVDLCN 2025 Dieu 25).
/// </summary>
/// <remarks>
/// <para>Ung vien van con tai khoan, nen khac UC-12: chi cat phan cua NHA TUYEN DUNG.</para>
/// <list type="bullet">
/// <item>Ho so: xoa ghi chu HR, danh dau <c>AnonymizedAt</c> → HR khong con thay ten, email, file CV. Giu trang
/// thai, moc thoi gian, diem AI de thong ke.</item>
/// <item>CV: xoa noi dung va file neu khong con ho so chua het han nao dung VA ung vien khong dat lam CV mac
/// dinh. CV mac dinh la "ung vien con dung": giu lai cho chinh ho, HR van bi chan qua ho so.</item>
/// </list>
/// </remarks>
public sealed class RetentionService : IRetentionService
{
    private readonly IApplicationRepository _applications;
    private readonly ICvRepository _cvs;
    private readonly CandidateDataEraser _files;
    private readonly RetentionPolicy _policy;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _clock;

    public RetentionService(
        IApplicationRepository applications,
        ICvRepository cvs,
        CandidateDataEraser files,
        RetentionPolicy policy,
        IUnitOfWork uow,
        TimeProvider clock)
    {
        _applications = applications;
        _cvs = cvs;
        _files = files;
        _policy = policy;
        _uow = uow;
        _clock = clock;
    }

    public async Task<RetentionResult> AnonymizeExpiredAsync(CancellationToken ct = default)
    {
        var now = _clock.GetUtcNow();

        // Loc tho bang thoi han NGAN nhat trong SQL, roi RetentionPolicy quyet dinh tung ho so (co dong y hay khong).
        var shortest = new[] { now.AddDays(-_policy.RejectedRetentionDays), now.AddMonths(-_policy.ConsentRetentionMonths) }.Max();
        var due = (await _applications.ListRejectedBeforeAsync(shortest, ct))
            .Where(a => a.RejectedAt is { } rejectedAt && _policy.IsDue(a.Status, rejectedAt, a.ConsentsToKeep, now))
            .ToList();
        if (due.Count == 0)
        {
            return new RetentionResult(0, 0);
        }

        var dueIds = due.Select(a => a.Id).ToList();
        foreach (var application in due)
        {
            application.Anonymize(now);
        }

        var files = new List<string>();
        foreach (var cvId in due.Select(a => a.CvId).Distinct())
        {
            var cv = await _cvs.GetByIdAsync(cvId, ct);
            if (cv is null || cv.IsErased || cv.IsDefault || await _applications.AnyActiveUsingCvAsync(cvId, dueIds, ct))
            {
                continue;
            }

            files.Add(cv.FilePath);
            cv.Erase();
        }

        // DB truoc, file sau: nguoc lai thi luu DB loi se de lai dong tro toi file da mat.
        await _uow.SaveChangesAsync(ct);
        await _files.PurgeFilesAsync(files, ct);
        return new RetentionResult(due.Count, files.Count);
    }
}
