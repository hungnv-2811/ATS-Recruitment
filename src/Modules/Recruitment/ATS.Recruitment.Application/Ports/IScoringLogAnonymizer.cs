namespace ATS.Recruitment.Application.Ports;

/// <summary>Mot don da het han luu tru, du de tim cac dong nhat ky thuoc ho so do.</summary>
public sealed record ExpiredApplicationRef(Guid ApplicationId, Guid JobId, Guid CvId, Guid CandidateUserId);

/// <summary>
/// Recruitment → AiScreening khi du lieu ung vien bi xoa (UC-12, UC-13): cat lien ket (user_id, cv_id,
/// application_id) trong nhat ky cham diem (QĐ-D6). Chi sua entity dang theo doi, KHONG SaveChanges —
/// luu chung voi phan xoa con lai.
/// </summary>
public interface IScoringLogAnonymizer
{
    /// <summary>UC-12: moi dong cua ung vien.</summary>
    Task AnonymizeAsync(Guid candidateUserId, IReadOnlyCollection<Guid> cvIds, CancellationToken ct = default);

    /// <summary>UC-13: chi dong thuoc cac ho so het han (ke ca xem truoc cho dung tin do) va cac CV bi xoa noi dung.</summary>
    Task AnonymizeExpiredAsync(
        IReadOnlyCollection<ExpiredApplicationRef> applications, IReadOnlyCollection<Guid> erasedCvIds,
        CancellationToken ct = default);
}
