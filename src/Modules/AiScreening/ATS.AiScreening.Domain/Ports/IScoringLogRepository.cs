using ATS.AiScreening.Domain.Entities;

namespace ATS.AiScreening.Domain.Ports;

/// <summary>Nhat ky cham diem (bang <c>scoring_logs</c>, FR-19).</summary>
public interface IScoringLogRepository
{
    /// <summary>
    /// Dua dong vao don vi cong viec hien tai, CHUA luu: lan luu ke tiep (diem cua don) ghi ca hai
    /// trong mot transaction, nen khong bao gio co diem ma thieu nhat ky (NFR-12).
    /// </summary>
    void Add(ScoringLogEntry entry);

    Task SaveAsync(CancellationToken ct = default);

    /// <summary>Nhat ky cua mot tin, moi nhat truoc.</summary>
    Task<(IReadOnlyList<ScoringLogEntry> Items, int Total)> ListByJobAsync(Guid jobId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// QĐ-D6: an danh cac dong thuoc mot ung vien. Chi SUA entity dang theo doi, KHONG luu — nguoi goi
    /// (xoa tai khoan) luu mot lan cho ca ba module.
    /// </summary>
    Task AnonymizeForCandidateAsync(Guid candidateUserId, IReadOnlyCollection<Guid> cvIds, CancellationToken ct = default);

    /// <summary>
    /// UC-13: cat lien ket o cac dong cua MOT ho so het han: dong cua don, dong ung vien xem truoc cho dung
    /// tin do, va moi dong cua CV bi xoa noi dung (<paramref name="erasedCvId"/>). Khong tu luu.
    /// </summary>
    Task AnonymizeForExpiredApplicationAsync(
        Guid candidateUserId, Guid applicationId, Guid jobId, Guid? erasedCvId, CancellationToken ct = default);
}
