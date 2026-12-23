namespace ATS.Recruitment.Application.Ports;

/// <summary>
/// Khi du lieu ung vien bi xoa (UC-12, UC-13), nho AiScreening an danh nhat ky cham cua ho (QĐ-D6).
/// </summary>
/// <remarks>
/// Interface dat o ben chu dong goi, adapter o AiScreening.Infrastructure. Chi SUA entity dang theo doi,
/// KHONG SaveChanges: nguoi goi luu mot lan chung voi phan xoa con lai nen hoac xoa het hoac khong xoa gi.
/// </remarks>
public interface ICandidateScoringLogEraser
{
    Task AnonymizeAsync(Guid candidateUserId, IReadOnlyCollection<Guid> cvIds, CancellationToken ct = default);

    /// <summary>UC-13: chi mot ho so het han; <paramref name="erasedCvId"/> khac null khi CV cua no bi xoa noi dung.</summary>
    Task AnonymizeExpiredAsync(
        Guid candidateUserId, Guid applicationId, Guid jobId, Guid? erasedCvId, CancellationToken ct = default);
}
