namespace ATS.Recruitment.Application.Contracts;

// DTO cua API Recruitment — TEN TRUONG dung docs/contracts.md muc 8.3 (UI cua TV3 dung theo).
// Moi trang thai/enum la CHUOI ("Open", "Applied", "Scheduled", "Hire"...) de JSON ra chuoi ma
// khong phai cau hinh JsonStringEnumConverter o Program.cs.

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

// ---- Job ------------------------------------------------------------------------------

public sealed record JobDto(
    Guid Id,
    string Title,
    string Description,
    string Requirements,
    string Location,
    string EmploymentType,
    string Status,
    DateTimeOffset? PostedAt,
    DateTimeOffset? ClosedAt,
    int ApplicationCount,
    string? Benefits,
    DateOnly? Deadline,
    bool IsExpired,
    string? ImageVersion = null);

/// <param name="Publish">true = dang ngay (Open), false = luu nhap (Draft).</param>
/// <param name="Deadline">Ngay cuoi nhan ho so (gio Viet Nam); null = khong han.</param>
public sealed record CreateJobRequest(
    string Title,
    string Description,
    string? Requirements,
    string? Location,
    string EmploymentType,
    bool Publish,
    string? Benefits = null,
    DateOnly? Deadline = null);

/// <summary>Truong null = giu nguyen. <c>Benefits</c> rong = xoa; xoa han thi gui <c>ClearDeadline = true</c>.</summary>
public sealed record UpdateJobRequest(
    string? Title,
    string? Description,
    string? Requirements,
    string? Location,
    string? EmploymentType,
    string? Benefits = null,
    DateOnly? Deadline = null,
    bool ClearDeadline = false);

/// <summary>
/// Mot tin trong danh sach da luu: chi thong tin the, KHONG co mo ta/yeu cau/quyen loi vi tin co the da dong.
/// </summary>
/// <param name="CanView">false = tin da dong va ung vien chua nop: khong mo duoc trang chi tiet.</param>
public sealed record SavedJobDto(
    Guid JobId,
    string Title,
    string Location,
    string EmploymentType,
    string Status,
    DateOnly? Deadline,
    bool IsExpired,
    bool CanView,
    DateTimeOffset SavedAt,
    string? ImageVersion = null);

/// <summary>HR dang tin, cho ung vien. <c>HrId</c> = HrProfile.Id — khong lo user id hay email.</summary>
public sealed record JobHrDto(Guid HrId, string FullName, bool IsFollowed);

public sealed record FollowedHrDto(Guid HrId, string FullName, DateTimeOffset FollowedAt);

/// <summary>Mot tin dang nhan ho so cua HR dang theo doi.</summary>
public sealed record FollowedHrJobDto(Guid HrId, JobDto Job);

/// <summary>Anh tai len, da tach khoi IFormFile.</summary>
public sealed record UploadJobImageCommand(long Length, Stream Content);

/// <param name="Version">Doi moi lan thay anh — dung lam ETag.</param>
public sealed record JobImageFile(Stream Content, string ContentType, string Version);

public sealed record JobSearchQuery(
    string? Search,
    string? Location,
    string? EmploymentType,
    int Page = 1,
    int PageSize = 20);

// ---- CV -------------------------------------------------------------------------------

/// <param name="HasText">false khi khong trich duoc chu (AI se khong cham duoc CV nay).</param>
public sealed record CvDto(
    Guid Id,
    string Name,
    string FileType,
    int FileSizeKb,
    bool IsDefault,
    DateTimeOffset UploadedAt,
    bool HasText);

/// <summary>Du lieu upload da tach khoi IFormFile (Application khong biet ASP.NET Core).</summary>
/// <param name="Consent">Ung vien da tich "dong y xu ly du lieu" (FR-23). false → tu choi, khong luu gi.</param>
public sealed record UploadCvCommand(string? Name, string? FileName, long Length, Stream Content, bool Consent);

/// <summary>File goc de tai ve.</summary>
public sealed record CvFile(Stream Content, string ContentType, string FileName);

// ---- Application ----------------------------------------------------------------------

/// <param name="KeepForFuture">Dong y giu ho so 12 thang de xet tin khac; khong gui = khong dong y (QĐ-C1).</param>
public sealed record ApplyRequest(Guid JobId, Guid CvId, bool KeepForFuture = false);

/// <param name="RejectionReason">
/// "MissingSkills" | "InsufficientExperience" | "PositionFilled" | "LocationOrSchedule" | "Other"; chi khi Status = Rejected.
/// Ung vien thay ly do nay.
/// </param>
/// <param name="NotifyCandidate">Gui email bao ket qua; chi co tac dung voi Hired va Rejected.</param>
public sealed record ChangeStatusRequest(
    string Status,
    string? Note,
    string? RejectionReason = null,
    bool NotifyCandidate = false);

public sealed record ApplicationDto(
    Guid Id,
    Guid JobId,
    string JobTitle,
    Guid CvId,
    string CvName,
    string Status,
    DateTimeOffset AppliedAt,
    int? AiScore,
    string? AiSummary,
    string? AiAdapterUsed,
    string ScreeningStatus,
    bool KeepForFuture = false,
    DateTimeOffset? ViewedAt = null,
    string? RejectionReason = null);

/// <param name="IsAnonymized">Ho so Tu choi da het thoi han luu tru (UC-13): ten la gia tri thay the, khong tai duoc CV.</param>
public sealed record RankedApplicationDto(
    Guid Id,
    string CandidateName,
    Guid CvId,
    string CvName,
    string Status,
    DateTimeOffset AppliedAt,
    int? AiScore,
    string? AiSummary,
    string? AiAdapterUsed,
    string ScreeningStatus,
    bool IsAnonymized = false);

/// <param name="HrNote">Chi HR chu tin thay; ung vien nhan null.</param>
/// <param name="CandidateLastActiveAt">
/// Lan gan nhat ung vien nop don hoac tai CV (NC-11). Chi HR chu tin thay; ung vien nhan null.
/// </param>
/// <param name="CandidateRecentlyActive">Hoat dong trong 30 ngay qua. Chi HR chu tin thay.</param>
public sealed record ApplicationDetailDto(
    Guid Id,
    Guid JobId,
    string JobTitle,
    string CandidateName,
    string? CandidateEmail,
    Guid CvId,
    string CvName,
    string Status,
    string? HrNote,
    DateTimeOffset AppliedAt,
    DateTimeOffset UpdatedAt,
    int? AiScore,
    string? AiSummary,
    string? AiAdapterUsed,
    string ScreeningStatus,
    DateTimeOffset? CandidateLastActiveAt = null,
    bool? CandidateRecentlyActive = null,
    bool IsAnonymized = false,
    string? RejectionReason = null,
    DateTimeOffset? ResultEmailSentAt = null);

// ---- Interview ------------------------------------------------------------------------

/// <param name="Mode">"online" | "onsite".</param>
public sealed record ScheduleInterviewRequest(
    DateTimeOffset ScheduledAt,
    string Mode,
    string LocationOrLink,
    string InterviewerName);

public sealed record InterviewDto(
    Guid Id,
    Guid ApplicationId,
    DateTimeOffset ScheduledAt,
    string Mode,
    string LocationOrLink,
    string InterviewerName,
    string Status,
    bool EmailSent,
    EvaluationDto? Evaluation);

public sealed record InterviewListItemDto(
    Guid Id,
    Guid ApplicationId,
    string JobTitle,
    string CandidateName,
    DateTimeOffset ScheduledAt,
    string Mode,
    string Status,
    bool EmailSent);

/// <param name="Recommendation">"Hire" | "Reject" | "Consider".</param>
public sealed record SubmitEvaluationRequest(int Rating, string? Comment, string Recommendation);

public sealed record EvaluationDto(Guid Id, int Rating, string? Comment, string Recommendation, DateTimeOffset CreatedAt);
