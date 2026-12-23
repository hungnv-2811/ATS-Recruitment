using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.SharedKernel;

namespace ATS.Recruitment.Application.Services;

/// <summary>Ket qua mot lan chay — CHI so luong, khong co gi dinh danh ai (ghi log duoc).</summary>
/// <param name="Applications">So don het han duoc (hoac se duoc) an danh.</param>
/// <param name="Cvs">So CV duoc (hoac se duoc) xoa noi dung va file.</param>
/// <param name="SkippedMissingFile">So don bi bo qua vi khong thay file CV.</param>
public sealed record RetentionResult(bool DryRun, int Applications, int Cvs, int SkippedMissingFile);

/// <summary>UC-13 / FR-21: an danh ho so Tu choi het thoi han luu tru. Chay lai khong lam gi them.</summary>
public sealed class RetentionService
{
    private readonly IApplicationRepository _applications;
    private readonly CandidateDataEraser _eraser;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _clock;

    public RetentionService(
        IApplicationRepository applications, CandidateDataEraser eraser, IUnitOfWork uow, TimeProvider clock)
    {
        _applications = applications;
        _eraser = eraser;
        _uow = uow;
        _clock = clock;
    }

    /// <param name="policy">Thoi han luu tru.</param>
    /// <param name="dryRun">true = chi dem, khong sua database, khong xoa file.</param>
    /// <param name="ct">Token huy.</param>
    public async Task<RetentionResult> RunAsync(RetentionPolicy policy, bool dryRun, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(policy);

        var now = _clock.GetUtcNow();
        var due = (await _applications.ListRejectedNotAnonymizedAsync(ct))
            .Where(a => policy.IsDue(a.Status, a.RejectedAt ?? a.UpdatedAt, a.ConsentsToKeep, now, a.KeepConsentWithdrawnAt))
            .ToList();
        var cvs = await _eraser.FindExpiredCvsAsync(due, ct);
        var ready = due.Where(a => !cvs.MissingFileCvIds.Contains(a.CvId)).ToList();
        var result = new RetentionResult(dryRun, ready.Count, cvs.Erasable.Count, due.Count - ready.Count);
        if (dryRun || ready.Count == 0)
        {
            return result;
        }

        var files = await _eraser.EraseExpiredAsync(ready, cvs.Erasable, now, ct);
        await _uow.SaveChangesAsync(ct);
        await _eraser.PurgeFilesAsync(files, ct);
        return result;
    }
}
