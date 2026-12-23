using ATS.Recruitment.Domain;
using ATS.SharedKernel;

namespace ATS.Recruitment.Application.Contracts;

// Cac service ATS.Api goi. Tham so userId luon la claim "sub" cua nguoi dang goi; service tu
// kiem quyen chu so huu (HR chu tin, ung vien chu CV/don) — RB8 ep o day, khong o UI.

public interface IJobService
{
    /// <summary>Danh sach cong khai: chi tin Open chua qua han.</summary>
    Task<Result<PagedResult<JobDto>>> SearchAsync(JobSearchQuery query, CancellationToken ct = default);

    /// <summary>Tin Open: ai cung xem duoc. Draft: chi HR chu tin. Closed: HR chu tin va ung vien da nop don. Con lai NotFound.</summary>
    Task<Result<JobDto>> GetAsync(Guid jobId, Guid? callerUserId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<JobDto>>> ListMineAsync(Guid hrUserId, CancellationToken ct = default);

    /// <summary>Tin Open chua qua han gan voi tin dang xem (khong gom chinh no). Khong xem duoc tin goc → NotFound.</summary>
    Task<Result<IReadOnlyList<JobDto>>> RelatedAsync(Guid jobId, Guid? callerUserId, int take, CancellationToken ct = default);

    Task<Result<IReadOnlyList<SavedJobDto>>> ListSavedAsync(Guid candidateUserId, CancellationToken ct = default);

    /// <summary>Chi luu duoc tin minh xem duoc; luu lai tin da luu van thanh cong.</summary>
    Task<Result> SaveAsync(Guid candidateUserId, Guid jobId, CancellationToken ct = default);

    /// <summary>Bo tin chua luu van thanh cong.</summary>
    Task<Result> UnsaveAsync(Guid candidateUserId, Guid jobId, CancellationToken ct = default);

    /// <summary>HR dang tin. Khong xem duoc tin → NotFound.</summary>
    Task<Result<JobHrDto>> GetHrAsync(Guid candidateUserId, Guid jobId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<FollowedHrDto>>> ListFollowedHrsAsync(Guid candidateUserId, CancellationToken ct = default);

    Task<Result<PagedResult<FollowedHrJobDto>>> ListFollowedHrJobsAsync(Guid candidateUserId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Theo doi lai HR dang theo doi van thanh cong.</summary>
    Task<Result> FollowHrAsync(Guid candidateUserId, Guid hrId, CancellationToken ct = default);

    /// <summary>Bo theo doi HR chua theo doi van thanh cong.</summary>
    Task<Result> UnfollowHrAsync(Guid candidateUserId, Guid hrId, CancellationToken ct = default);

    /// <summary>HR chu tin tai len / thay anh (PNG, JPEG, WebP; kiem noi dung file).</summary>
    Task<Result> SetImageAsync(Guid hrUserId, Guid jobId, UploadJobImageCommand command, CancellationToken ct = default);

    /// <summary>Go anh; tin khong co anh van thanh cong.</summary>
    Task<Result> RemoveImageAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default);

    /// <summary>Cung quyen xem nhu <see cref="GetAsync"/>.</summary>
    Task<Result<JobImageFile>> GetImageAsync(Guid jobId, Guid? callerUserId, CancellationToken ct = default);

    Task<Result<JobDto>> CreateAsync(Guid hrUserId, CreateJobRequest request, CancellationToken ct = default);

    Task<Result<JobDto>> UpdateAsync(Guid hrUserId, Guid jobId, UpdateJobRequest request, CancellationToken ct = default);

    Task<Result> PublishAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default);

    Task<Result> CloseAsync(Guid hrUserId, Guid jobId, CancellationToken ct = default);
}

public interface ICvService
{
    Task<Result<IReadOnlyList<CvDto>>> ListAsync(Guid candidateUserId, CancellationToken ct = default);

    /// <summary>pdf/docx, toi da 5 MB; trich text dong bo; CV dau tien tu thanh mac dinh.</summary>
    Task<Result<CvDto>> UploadAsync(Guid candidateUserId, UploadCvCommand command, CancellationToken ct = default);

    /// <summary>Sinh CV DOCX tu form roi luu nhu mot CV upload. Form khong duoc luu lai.</summary>
    Task<Result<CvDto>> CreateAsync(Guid candidateUserId, CvForm form, CancellationToken ct = default);

    /// <summary>CV da dung de nop don → Conflict.</summary>
    Task<Result> DeleteAsync(Guid candidateUserId, Guid cvId, CancellationToken ct = default);

    Task<Result> SetDefaultAsync(Guid candidateUserId, Guid cvId, CancellationToken ct = default);

    /// <summary>File goc cua chinh ung vien; CV cua nguoi khac → NotFound.</summary>
    Task<Result<CvFile>> GetFileAsync(Guid candidateUserId, Guid cvId, CancellationToken ct = default);
}

public interface IApplicationService
{
    Task<Result<ApplicationDto>> ApplyAsync(Guid candidateUserId, ApplyRequest request, CancellationToken ct = default);

    Task<Result<IReadOnlyList<ApplicationDto>>> ListMineAsync(Guid candidateUserId, CancellationToken ct = default);

    /// <summary>
    /// Xep theo BAC tang cham (AI truoc, roi Ngu nghia, Tu khoa), trong moi bac theo diem giam dan; don chua
    /// cham o cuoi nhung van hien (QĐ-C2 y 5, RB9).
    /// </summary>
    Task<Result<PagedResult<RankedApplicationDto>>> ListForJobAsync(
        Guid hrUserId,
        Guid jobId,
        string? status,
        int page = 1,
        int pageSize = 50,
        CancellationToken ct = default);

    /// <summary>Ung vien rut dong y giu ho so (FR-23); goi lai la vo hai.</summary>
    Task<Result> WithdrawKeepConsentAsync(Guid candidateUserId, Guid applicationId, CancellationToken ct = default);

    Task<Result<ApplicationDetailDto>> GetDetailAsync(Guid callerUserId, Guid applicationId, CancellationToken ct = default);

    Task<Result<CvFile>> GetCvFileAsync(Guid callerUserId, Guid applicationId, CancellationToken ct = default);

    /// <summary>Email bao ket qua loi khong lam hong viec chuyen trang thai: ResultEmailSentAt de trong, HR gui lai sau.</summary>
    Task<Result> ChangeStatusAsync(Guid hrUserId, Guid applicationId, ChangeStatusRequest request, CancellationToken ct = default);

    /// <summary>Gui email bao ket qua cho don da Hired/Rejected ma chua gui duoc.</summary>
    Task<Result> SendResultEmailAsync(Guid hrUserId, Guid applicationId, CancellationToken ct = default);
}

/// <summary>UC-13 — Worker goi hang ngay.</summary>
public interface IRetentionService
{
    /// <summary>An danh moi ho so Tu choi da het thoi han. Chay lai khong lam gi them (idempotent).</summary>
    Task<RetentionResult> AnonymizeExpiredAsync(CancellationToken ct = default);
}

public sealed record RetentionResult(int ApplicationCount, int CvCount);

public interface IInterviewService
{
    /// <summary>Luu truoc, gui mail moi SAU va NGOAI transaction; SMTP loi → EmailSent=false, van thanh cong.</summary>
    Task<Result<InterviewDto>> ScheduleAsync(Guid hrUserId, Guid applicationId, ScheduleInterviewRequest request, CancellationToken ct = default);

    Task<Result<IReadOnlyList<InterviewDto>>> ListByApplicationAsync(Guid callerUserId, Guid applicationId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<InterviewListItemDto>>> ListUpcomingForHrAsync(Guid hrUserId, CancellationToken ct = default);

    /// <summary>SMTP van loi → External (502).</summary>
    Task<Result> ResendInviteAsync(Guid hrUserId, Guid interviewId, CancellationToken ct = default);

    /// <summary>Nhap danh gia → buoi phong van chuyen Done.</summary>
    Task<Result<EvaluationDto>> SubmitEvaluationAsync(Guid hrUserId, Guid interviewId, SubmitEvaluationRequest request, CancellationToken ct = default);
}
