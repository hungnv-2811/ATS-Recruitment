namespace ATS.AiScreening.Domain.Entities;

/// <summary>
/// Dau "ho so nay da duoc dem trong lo nay" (bang <c>aiscreening.screening_job_items</c>, NFR-08).
/// </summary>
/// <remarks>
/// Hang doi giao IT NHAT mot lan: Worker chet sau khi cham nhung truoc khi xac nhan thi viec duoc giao
/// lai. Khoa chinh (lo, don) bao dam moi ho so chi cong tien do MOT lan, nen khong bao gio vuot 100%.
/// </remarks>
public sealed class ScreeningJobItem
{
    /// <summary>Danh cho EF Core.</summary>
    private ScreeningJobItem()
    {
    }

    public ScreeningJobItem(Guid screeningJobId, Guid applicationId, bool succeeded, DateTimeOffset recordedAt)
    {
        ScreeningJobId = screeningJobId;
        ApplicationId = applicationId;
        Succeeded = succeeded;
        RecordedAt = recordedAt;
    }

    public Guid ScreeningJobId { get; private set; }

    public Guid ApplicationId { get; private set; }

    public bool Succeeded { get; private set; }

    public DateTimeOffset RecordedAt { get; private set; }
}
