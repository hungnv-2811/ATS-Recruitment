namespace ATS.Recruitment.Application.Ports;

/// <summary>
/// Khi ung vien xoa du lieu (UC-12), nho AiScreening an danh nhat ky cham cua ho (QĐ-D6).
/// </summary>
/// <remarks>
/// Interface dat o ben chu dong goi, adapter o AiScreening.Infrastructure. Chi SUA entity dang theo doi,
/// KHONG SaveChanges: Identity luu mot lan cho ca ba module nen hoac xoa het hoac khong xoa gi.
/// </remarks>
public interface ICandidateScoringLogEraser
{
    Task AnonymizeAsync(Guid candidateUserId, IReadOnlyCollection<Guid> cvIds, CancellationToken ct = default);
}
