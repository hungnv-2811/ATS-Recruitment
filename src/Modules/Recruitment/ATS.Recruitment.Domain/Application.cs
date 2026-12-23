using ATS.SharedKernel;

namespace ATS.Recruitment.Domain;

/// <summary>
/// Don ung tuyen (recruitment.applications): ung vien + tin + CV da chon + trang thai nghiep vu.
/// </summary>
/// <remarks>
/// State machine (use-cases.md muc 4): <c>Applied → Screening → Interview → Hired</c>, tu moi
/// trang thai chua ket thuc co the sang <c>Rejected</c>; khong nhay coc. Trang thai nay DOC LAP
/// voi trang thai cham AI (RB9) — diem AI khong bao gio tu chuyen no.
/// Ngoai le co chu dich duy nhat: hen phong van dua don Applied/Screening thang sang Interview
/// (<see cref="EnterInterviewStage"/>, contracts.md 8.3).
/// </remarks>
public sealed class Application : Entity<Guid>
{
    public const int HrNoteMaxLength = 4000;

    private Application()
    {
    }

    private Application(Guid id, Guid jobId, Guid candidateId, Guid cvId, bool keepForFuture, DateTimeOffset now)
        : base(id)
    {
        JobId = jobId;
        CandidateId = candidateId;
        CvId = cvId;
        Status = ApplicationStatus.Applied;
        AppliedAt = now;
        UpdatedAt = now;
        KeepConsentAt = keepForFuture ? now : null;
    }

    public Guid JobId { get; private set; }

    public Guid CandidateId { get; private set; }

    public Guid CvId { get; private set; }

    public ApplicationStatus Status { get; private set; }

    /// <summary>Ghi chu rieng cua HR — ung vien khong thay.</summary>
    public string? HrNote { get; private set; }

    public DateTimeOffset AppliedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Luc HR chuyen sang Tu choi — moc tinh thoi han luu tru (QĐ-C1). Khong dung UpdatedAt vi cot do con doi vi viec khac.</summary>
    public DateTimeOffset? RejectedAt { get; private set; }

    /// <summary>Ly do tu choi; null khi chua bi tu choi, hoac bi tu choi ma HR khong chon ly do.</summary>
    public RejectionReason? RejectionReason { get; private set; }

    /// <summary>Lan dau HR chu tin mo ho so. Ung vien thay moc nay.</summary>
    public DateTimeOffset? FirstViewedAt { get; private set; }

    /// <summary>Luc email bao ket qua (Nhan / Tu choi) gui thanh cong; null = chua gui.</summary>
    public DateTimeOffset? ResultEmailSentAt { get; private set; }

    /// <summary>Luc ung vien tich "giu ho so 12 thang" (FR-23). Null = khong dong y (mac dinh).</summary>
    public DateTimeOffset? KeepConsentAt { get; private set; }

    /// <summary>Luc ung vien rut dong y. Giu ca hai moc de chung minh duoc da tung dong y va da rut luc nao.</summary>
    public DateTimeOffset? KeepConsentWithdrawnAt { get; private set; }

    /// <summary>Luc ho so bi an danh vi het thoi han (UC-13). Trang thai van la Tu choi.</summary>
    public DateTimeOffset? AnonymizedAt { get; private set; }

    public bool ConsentsToKeep => KeepConsentAt is not null && KeepConsentWithdrawnAt is null;

    public bool IsAnonymized => AnonymizedAt is not null;

    public bool IsFinal => Status is ApplicationStatus.Hired or ApplicationStatus.Rejected;

    /// <param name="keepForFuture">Ung vien dong y giu ho so de xet tin khac; mac dinh KHONG.</param>
    public static Application Submit(Guid jobId, Guid candidateId, Guid cvId, DateTimeOffset now, bool keepForFuture = false)
        => new(Guid.CreateVersion7(), jobId, candidateId, cvId, keepForFuture, now);

    /// <summary>Buoc ke tiep hop le duy nhat tren nhanh chinh (null neu da ket thuc / Interview→Hired la cuoi).</summary>
    public static ApplicationStatus? NextOnMainPath(ApplicationStatus from) => from switch
    {
        ApplicationStatus.Applied => ApplicationStatus.Screening,
        ApplicationStatus.Screening => ApplicationStatus.Interview,
        ApplicationStatus.Interview => ApplicationStatus.Hired,
        _ => null,
    };

    public static bool CanTransition(ApplicationStatus from, ApplicationStatus to)
    {
        if (from is ApplicationStatus.Hired or ApplicationStatus.Rejected)
        {
            return false;
        }

        return to == ApplicationStatus.Rejected || NextOnMainPath(from) == to;
    }

    /// <summary>HR chuyen trang thai theo dung luat; kem ghi chu (tuy chon).</summary>
    public Result ChangeStatus(ApplicationStatus to, string? note, DateTimeOffset now, RejectionReason? rejectionReason = null)
    {
        if (!Enum.IsDefined(to))
        {
            return Result.Failure(Error.Validation("Trang thai khong hop le."));
        }

        if (!CanTransition(Status, to))
        {
            return Result.Failure(Error.Validation($"Khong the chuyen tu {Status} sang {to}."));
        }

        if (rejectionReason is not null && to != ApplicationStatus.Rejected)
        {
            return Result.Failure(Error.Validation("Chi chon ly do khi chuyen sang Rejected."));
        }

        var noteResult = SetNote(note);
        if (noteResult.IsFailure)
        {
            return noteResult;
        }

        Status = to;
        UpdatedAt = now;
        if (to == ApplicationStatus.Rejected)
        {
            RejectedAt = now;
            RejectionReason = rejectionReason;
        }

        return Result.Success();
    }

    /// <summary>HR mo ho so. Chi ghi lan dau; khong dung toi UpdatedAt vi trang thai khong doi.</summary>
    /// <returns>true neu day la lan dau.</returns>
    public bool MarkViewed(DateTimeOffset now)
    {
        if (FirstViewedAt is not null)
        {
            return false;
        }

        FirstViewedAt = now;
        return true;
    }

    public void MarkResultEmailSent(DateTimeOffset now) => ResultEmailSentAt = now;

    /// <summary>Hen phong van: Applied/Screening → Interview; dang Interview thi giu nguyen.</summary>
    public Result EnterInterviewStage(DateTimeOffset now)
    {
        if (IsFinal)
        {
            return Result.Failure(Error.Validation($"Don da ket thuc ({Status}), khong hen phong van duoc."));
        }

        if (Status != ApplicationStatus.Interview)
        {
            Status = ApplicationStatus.Interview;
            UpdatedAt = now;
        }

        return Result.Success();
    }

    /// <summary>
    /// Xoa ghi chu HR khi ung vien xoa du lieu (NC-12): ghi chu tu do co the chua thong tin ca nhan.
    /// Trang thai va moc thoi gian giu lai — la lich su tuyen dung, khong dinh danh ai.
    /// </summary>
    public void EraseHrNote() => HrNote = null;

    /// <summary>Rut dong y giu ho so; goi lai la vo hai. Lan chay UC-13 ke tiep ap lai thoi han 30 ngay.</summary>
    public void WithdrawKeepConsent(DateTimeOffset now)
    {
        if (ConsentsToKeep)
        {
            KeepConsentWithdrawnAt = now;
        }
    }

    /// <summary>UC-13: ho so Tu choi het thoi han — xoa ghi chu HR va danh dau; HR khong con doc duoc ten, email, CV.</summary>
    public void Anonymize(DateTimeOffset now)
    {
        if (Status != ApplicationStatus.Rejected)
        {
            throw new InvalidOperationException("Chi an danh ho so da Tu choi.");
        }

        HrNote = null;
        AnonymizedAt ??= now;
    }

    private Result SetNote(string? note)
    {
        if (note is null)
        {
            return Result.Success();
        }

        if (note.Length > HrNoteMaxLength)
        {
            return Result.Failure(Error.Validation($"Ghi chu toi da {HrNoteMaxLength} ky tu."));
        }

        HrNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        return Result.Success();
    }
}
