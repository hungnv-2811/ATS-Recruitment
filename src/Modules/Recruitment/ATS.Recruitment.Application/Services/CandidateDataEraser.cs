using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using Microsoft.Extensions.Logging;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Application.Services;

/// <summary>
/// Phan cua module Recruitment khi ung vien xoa du lieu (UC-12, NC-12). Goi tu Identity qua
/// <c>IUserDataEraser</c> (adapter o Infrastructure) — Identity khong biet gi ve CV hay don.
/// </summary>
/// <remarks>
/// <para>Xoa gi, giu gi va vi sao:</para>
/// <list type="bullet">
/// <item><b>CV khong don nao dung</b> → xoa han dong + file.</item>
/// <item><b>CV da nop vao don</b> → giu dong (FK Restrict tu <c>applications</c>), xoa ten, noi dung
/// trich xuat, duong dan; file xoa sau khi luu DB.</item>
/// <item><b>Tin da luu</b> → xoa han: la so thich ca nhan, to chuc khong can giu.</item>
/// <item><b>HR dang theo doi</b> → xoa han, cung ly do.</item>
/// <item><b>Ho so ung vien</b> → giu dong (don tro toi), xoa ho ten, so dien thoai, dia chi.</item>
/// <item><b>Don ung tuyen</b> → giu trang thai va moc thoi gian (lich su tuyen dung cua to chuc),
/// xoa ghi chu HR vi la van ban tu do co the chua thong tin ca nhan.</item>
/// <item><b>Diem AI, cau hoi phong van</b> → giu: sinh tu <c>AnonymizedCv</c> da go PII (ADR-3), va sau
/// buoc tren khong con noi duoc toi mot nguoi cu the.</item>
/// </list>
/// <para>KHONG goi SaveChanges — nguoi goi luu mot lan cho ca Identity lan Recruitment.</para>
/// </remarks>
public sealed class CandidateDataEraser
{
    private readonly ICandidateRepository _candidates;
    private readonly ICvRepository _cvs;
    private readonly IApplicationRepository _applications;
    private readonly IFileStorage _storage;
    private readonly ISavedJobRepository _saved;
    private readonly IFollowedHrRepository _followed;
    private readonly IScoringLogAnonymizer _scoringLog;
    private readonly ILogger<CandidateDataEraser> _logger;

    public CandidateDataEraser(
        ICandidateRepository candidates,
        ICvRepository cvs,
        IApplicationRepository applications,
        IFileStorage storage,
        ISavedJobRepository saved,
        IFollowedHrRepository followed,
        IScoringLogAnonymizer scoringLog,
        ILogger<CandidateDataEraser> logger)
    {
        _candidates = candidates;
        _cvs = cvs;
        _applications = applications;
        _storage = storage;
        _saved = saved;
        _followed = followed;
        _scoringLog = scoringLog;
        _logger = logger;
    }

    public async Task<CandidateErasure> EraseAsync(Guid userId, CancellationToken ct = default)
    {
        var candidate = await _candidates.GetByUserIdAsync(userId, ct);
        if (candidate is null)
        {
            return CandidateErasure.None;
        }

        var files = new List<string>();
        var cvs = await _cvs.ListByCandidateAsync(candidate.Id, ct);
        foreach (var cv in cvs)
        {
            if (!cv.IsErased)
            {
                files.Add(cv.FilePath);
            }

            if (await _applications.AnyUsingCvAsync(cv.Id, ct))
            {
                cv.Erase();
            }
            else
            {
                await _cvs.DeleteAsync(cv, ct);
            }
        }

        // ListByCandidateAsync tra ban AsNoTracking — nap lai tung don qua GetByIdAsync (duoc theo doi)
        // thi thay doi moi duoc luu. Mot ung vien chi co vai don nen khong dang ke.
        var applications = await _applications.ListByCandidateAsync(candidate.Id, ct);
        foreach (var summary in applications)
        {
            var application = await _applications.GetByIdAsync(summary.Id, ct);
            application?.EraseHrNote();
        }

        foreach (var saved in await _saved.ListByCandidateAsync(candidate.Id, ct))
        {
            await _saved.DeleteAsync(saved, ct);
        }

        foreach (var followed in await _followed.ListByCandidateAsync(candidate.Id, ct))
        {
            await _followed.DeleteAsync(followed, ct);
        }

        await _scoringLog.AnonymizeAsync(userId, cvs.Select(c => c.Id).ToList(), ct);
        candidate.Erase();
        return new CandidateErasure(cvs.Count, applications.Count, files);
    }

    /// <summary>
    /// UC-13, buoc 1 (chi DOC): voi cac don da het han, CV nao duoc xoa noi dung va CV nao khong thay file.
    /// CV duoc xoa khi khong con don nao chua an danh tro toi VA khong phai CV mac dinh (ung vien con dung —
    /// xoa khong lay lai duoc nen chon giu; HR van mat quyen doc qua don da an danh).
    /// </summary>
    public async Task<ExpiredCvs> FindExpiredCvsAsync(IReadOnlyCollection<JobApplication> expired, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(expired);

        var ids = expired.Select(a => a.Id).ToHashSet();
        var erasable = new List<Cv>();
        var missing = new HashSet<Guid>();
        foreach (var cvId in expired.Select(a => a.CvId).Distinct())
        {
            var cv = await _cvs.GetByIdAsync(cvId, ct);
            if (cv is null || cv.IsErased || cv.IsDefault || await _applications.AnyLiveUsingCvAsync(cvId, ids, ct))
            {
                continue;
            }

            // Khong thay file = co the Worker tro sai thu muc: xoa duong dan trong DB luc nay se bo lai file
            // vinh vien. De nguyen, lan sau lam lai.
            if (await FileExistsAsync(cv.FilePath, ct))
            {
                erasable.Add(cv);
            }
            else
            {
                missing.Add(cv.Id);
            }
        }

        return new ExpiredCvs(erasable, missing);
    }

    /// <summary>UC-13, buoc 2: sua entity (KHONG SaveChanges). Tra ve file phai xoa SAU khi luu.</summary>
    public async Task<IReadOnlyList<string>> EraseExpiredAsync(
        IReadOnlyCollection<JobApplication> expired, IReadOnlyCollection<Cv> cvs, DateTimeOffset now,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(expired);
        ArgumentNullException.ThrowIfNull(cvs);

        var users = (await _candidates.GetByIdsAsync(expired.Select(a => a.CandidateId).Distinct().ToList(), ct))
            .ToDictionary(c => c.Id, c => c.UserId);
        await _scoringLog.AnonymizeExpiredAsync(
            expired.Select(a => new ExpiredApplicationRef(a.Id, a.JobId, a.CvId, users[a.CandidateId])).ToList(),
            cvs.Select(c => c.Id).ToList(),
            ct);

        foreach (var application in expired)
        {
            application.Anonymize(now);
        }

        var files = cvs.Select(c => c.FilePath).ToList();
        foreach (var cv in cvs)
        {
            cv.Erase();
        }

        return files;
    }

    private async Task<bool> FileExistsAsync(string path, CancellationToken ct)
    {
        try
        {
            await (await _storage.ReadAsync(path, ct)).DisposeAsync();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public async Task PurgeFilesAsync(IEnumerable<string> paths, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(paths);

        foreach (var path in paths)
        {
            try
            {
                await _storage.DeleteAsync(path, ct);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // DB da xoa duong dan nen file con sot khong ai tro toi duoc nua. Log de don tay.
                _logger.LogWarning(ex, "Khong xoa duoc file CV {Path} khi xoa du lieu ung vien.", path);
            }
        }
    }
}

public sealed record ExpiredCvs(IReadOnlyList<Cv> Erasable, IReadOnlySet<Guid> MissingFileCvIds);

public sealed record CandidateErasure(int CvCount, int ApplicationCount, IReadOnlyList<string> FilePaths)
{
    public static CandidateErasure None { get; } = new(0, 0, []);
}
