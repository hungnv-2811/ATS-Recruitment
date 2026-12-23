# Contracts — Interface & DTO

> TV2 phụ trách. Contract-first: interface & DTO chốt trước tuần 3, team làm song song.

## 1. Nguyên tắc

- **Domain định nghĩa Port** (interface). Infrastructure viết Adapter.
- **Application dùng Port qua DI**, không đụng SDK/EF trực tiếp.
- **DTO tách khỏi Entity.** DTO nằm ở Application/Api layer; Entity ở Domain.
- **Value Object cho concept quan trọng.** `AnonymizedCv`, `CacheKey`, `Score` không phải string/int.

## 2. Port trong Domain

### 2.1. Recruitment.Domain

```csharp
namespace ATS.Recruitment.Domain.Ports;

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Job>> ListOpenAsync(CancellationToken ct);
    Task AddAsync(Job job, CancellationToken ct);
    Task UpdateAsync(Job job, CancellationToken ct);
}

public interface ICandidateRepository
{
    Task<Candidate?> GetByUserIdAsync(Guid userId, CancellationToken ct);
    Task<Candidate?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(Candidate candidate, CancellationToken ct);
}

public interface ICvRepository
{
    Task<Cv?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Cv>> ListByCandidateAsync(Guid candidateId, CancellationToken ct);
    Task AddAsync(Cv cv, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IApplicationRepository
{
    Task<Application?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Application>> ListByJobAsync(Guid jobId, CancellationToken ct);
    Task<IReadOnlyList<Application>> ListByCandidateAsync(Guid candidateId, CancellationToken ct);
    Task AddAsync(Application application, CancellationToken ct);
    Task UpdateStatusAsync(Guid id, ApplicationStatus status, CancellationToken ct);
}

public interface IInterviewRepository
{
    Task<Interview?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(Interview interview, CancellationToken ct);
}

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct);
    Task<Stream> ReadAsync(string path, CancellationToken ct);
    Task DeleteAsync(string path, CancellationToken ct);
}
```

> **`IAnonymizer` KHÔNG nằm ở đây.** Nó thuộc `AiScreening.Domain` (mục 2.2) cùng với
> `AnonymizedCv`. Đặt ở `Recruitment.Domain` thì module này phải tham chiếu kiểu của module
> kia — vi phạm quy tắc "không reference chéo" (`architecture.md` mục 3.3) — và constructor
> `internal` của `AnonymizedCv` sẽ không biên dịch được qua ranh giới assembly. Xem ADR-3.

### 2.2. AiScreening.Domain — hai port AI

```csharp
namespace ATS.AiScreening.Domain.Ports;

public interface IAiScoringService
{
    Task<ScreeningResult> ScoreAsync(
        AnonymizedCv cv,
        JobRequirement jd,
        CancellationToken ct);
}

public interface IInterviewQuestionGenerator
{
    Task<IReadOnlyList<InterviewQuestion>> GenerateAsync(
        AnonymizedCv cv,
        JobRequirement jd,
        CancellationToken ct);
}

// Ẩn danh CV — sống ở ĐÂY, không ở Recruitment (ADR-3).
// SimpleAnonymizer implement port này NGAY TRONG Domain, nhờ đó tạo được
// AnonymizedCv (ctor internal) mà không cần InternalsVisibleTo.
public interface IAnonymizer
{
    // known: CandidatePii(FullName, Email, Phone, Address) lấy từ hồ sơ chủ CV — chỉ để gỡ (ai-integration.md mục 3).
    Task<AnonymizedCv> AnonymizeAsync(string rawCvText, CandidatePii? known = null, CancellationToken ct = default);
}

// Port cấp thấp cho phase 2: adapter Infrastructure chỉ được cầm string,
// KHÔNG bao giờ cầm quyền tạo AnonymizedCv.
public interface IPiiRedactor
{
    Task<string> RedactAsync(string rawCvText, CancellationToken ct);
}

public interface IScreeningQueue
{
    Task EnqueueAsync(ScreeningTask task, CancellationToken ct);
    Task<ScreeningTask?> DequeueAsync(CancellationToken ct);
}

// Cache theo NỘI DUNG, không gắn application_id — dùng được cả khi ứng viên
// preview lúc chưa nộp đơn (UC-05). Xem database-design.md mục 2.
public interface IAiScoreCacheRepository
{
    Task<CachedScore?> GetAsync(CacheKey key, CancellationToken ct);
    Task SaveAsync(CacheKey key, ScreeningResult result, CancellationToken ct);
}

// Hạn mức AI — hiện thực RB2 ($20-30 cả kỳ).
public interface IAiUsageQuota
{
    Task<bool> TryConsumePreviewAsync(Guid userId, CancellationToken ct);
    Task<bool> TryConsumeBatchAsync(Guid userId, CancellationToken ct);
    Task<QuotaStatus> GetStatusAsync(Guid userId, CancellationToken ct);
}

public interface IAiScoreRepository
{
    Task<AiScore?> GetByApplicationAsync(Guid applicationId, CancellationToken ct);
    Task<AiScore?> GetByCacheKeyAsync(string cacheKey, CancellationToken ct);
    Task UpsertAsync(AiScore score, CancellationToken ct);
}

public interface IScreeningJobRepository
{
    Task<ScreeningJob?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(ScreeningJob job, CancellationToken ct);
    Task UpdateProgressAsync(Guid id, int done, int failed, CancellationToken ct);
}
```

### 2.3. Identity.Domain

```csharp
namespace ATS.Identity.Domain.Ports;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(User user, CancellationToken ct);
}

public interface IPasswordHasher
{
    string Hash(string plainPassword);
    bool Verify(string plainPassword, string hash);
}

public interface ITokenIssuer
{
    string IssueAccessToken(User user);
}

// "Quên mật khẩu" — token lưu dạng HASH, dùng một lần, hết hạn 30 phút.
public interface IPasswordResetTokenRepository
{
    Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken ct);
    Task AddAsync(PasswordResetToken token, CancellationToken ct);
    Task MarkUsedAsync(Guid id, CancellationToken ct);
    Task InvalidateAllForUserAsync(Guid userId, CancellationToken ct);
}
```

### 2.4. Gửi email — `ATS.SharedKernel`

Hai module cùng cần gửi email (Identity: đặt lại mật khẩu; Recruitment: lời mời phỏng vấn).
Port đặt ở `SharedKernel` vì đây là **hạ tầng kỹ thuật, không mang nghiệp vụ** — đúng ranh
giới mà `architecture.md` mục 3 đặt ra cho SharedKernel. Nếu để ở một module thì module kia
phải reference chéo.

```csharp
namespace ATS.SharedKernel.Ports;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}

public sealed record EmailMessage(
    string ToAddress,
    string Subject,
    string HtmlBody,
    string? PlainTextBody = null);
```

Adapter: `SmtpEmailSender` (MailHog khi dev, SMTP thật khi deploy) và `NullEmailSender` (ghi
log rồi bỏ qua — dùng trong test và khi chưa cấu hình SMTP). Gửi email **không bao giờ** được
làm hỏng nghiệp vụ: nếu SMTP lỗi thì buổi phỏng vấn vẫn phải được lưu.

### 2.5. Cross-module port (Recruitment → AiScreening)

Đặt trong `Recruitment.Application` (vì Recruitment là bên chủ động gọi):

```csharp
namespace ATS.Recruitment.Application.Ports;

public interface IApplicationScreeningTrigger
{
    Task RequestScreeningAsync(Guid applicationId, CancellationToken ct);
}
```

Adapter implement ở `AiScreening.Infrastructure.ScreeningTriggerAdapter` — thin wrapper enqueue vào Redis.

## 3. Value Objects quan trọng

```csharp
// AiScreening.Domain
public sealed record AnonymizedCv
{
    public string Text { get; }
    public IReadOnlyList<string> Skills { get; }
    public IReadOnlyList<string> ExperienceKeywords { get; }

    // Constructor internal — chỉ IAnonymizer được tạo
    internal AnonymizedCv(string text, IEnumerable<string> skills, IEnumerable<string> exp) { ... }
}

public sealed record CacheKey(string Value)
{
    public static CacheKey From(string cvText, string jdText, string modelVersion, string promptVersion)
        => new(Sha256($"{cvText}|{jdText}|{modelVersion}|{promptVersion}"));
}

public sealed record Score
{
    public int Value { get; }
    public Score(int value)
    {
        if (value < 0 || value > 100) throw new ArgumentException(nameof(value));
        Value = value;
    }
}

public sealed record ScreeningResult(
    Score Score,
    string Summary,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Gaps,
    string AdapterUsed);

public sealed record InterviewQuestion(
    string Category,   // "technical" | "behavioral" | "situational"
    string Question,
    string Source);    // "AI" | "Manual" | "Template"

public sealed record CachedScore(
    Score Score,
    string Summary,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Gaps,
    string AdapterUsed,
    string ModelVersion,
    string PromptVersion,
    DateTime CreatedAt);

public sealed record QuotaStatus(
    int PreviewUsedToday,
    int PreviewLimitPerDay,
    int BatchUsedToday,
    int BatchLimitPerDay);

public sealed record JobRequirement(
    string Title,
    string Description,
    IReadOnlyList<string> RequiredSkills,
    IReadOnlyList<string> NiceToHaveSkills,
    int MinYearsExperience);
```

## 4. DTO cho API

### Đăng ký / đăng nhập

```csharp
public record RegisterRequest(string Email, string Password, string FullName, string Role);
public record LoginRequest(string Email, string Password);
public record LoginResponse(string AccessToken, string Role, Guid UserId);

public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Token, string NewPassword);
```

### CV

```csharp
public record CvDto(Guid Id, string Name, string FileType, int FileSizeKb,
                    bool IsDefault, DateTime UploadedAt);
public record UploadCvRequest(string Name);  // file gửi qua multipart
```

### Job

```csharp
public record JobDto(Guid Id, string Title, string Description, string Location,
                     string EmploymentType, string Status, DateTime PostedAt);
public record CreateJobRequest(string Title, string Description, string Requirements,
                                string Location, string EmploymentType);
```

### Application

```csharp
public record ApplyRequest(Guid JobId, Guid CvId);
public record ApplicationDto(Guid Id, Guid JobId, string JobTitle, Guid CvId, string CvName,
                              string Status, DateTime AppliedAt,
                              int? AiScore, string? AiSummary,
                              string? AiAdapterUsed,      // "OpenAI" | "Embedding" | "Keyword"
                              string ScreeningStatus);    // Pending|Processing|Scored|Failed
```

### AI

```csharp
public record ScorePreviewRequest(Guid CvId, Guid JobId);
public record ScorePreviewResponse(int Score, string Summary,
                                    IReadOnlyList<string> Strengths,
                                    IReadOnlyList<string> Gaps,
                                    string AdapterUsed,   // tầng nào tạo ra điểm này
                                    bool CacheHit,
                                    int PreviewRemainingToday,
                                    FitGuidanceDto Guidance,   // hướng dẫn đọc điểm (FR-AI-01)
                                    IReadOnlyList<RequirementCheckDto> Requirements,   // FR-27, có cả ở AiScoreDto
                                    IReadOnlyList<OtherCvMatchDto> OtherCvMatches);    // FR-28, HR không thấy

public record RequirementCheckDto(string Requirement, bool IsRequired,
                                  string Status,       // "Met" | "Unclear" | "NotFound"
                                  string? Evidence);   // trích từ CV đã ẩn danh; null khi CV/tin đã đổi hoặc CV đã xoá
public record OtherCvMatchDto(Guid CvId, string CvName, IReadOnlyList<string> Skills);

public record FitGuidanceDto(string Level,              // "Strong" | "Partial" | "Low"
                             int RecommendThreshold,    // 75
                             bool KeywordStuffingSuspected,
                             IReadOnlyList<string> RepeatedSkills);

public record StartScreeningRequest(Guid JobId);
public record ScreeningJobDto(Guid Id, int TargetCount, int DoneCount, int FailedCount,
                               string Status);

public record GenerateQuestionsRequest(Guid ApplicationId);
public record InterviewQuestionDto(string Category, string Question, string Source);
```

## 5. REST endpoint (phác thảo)

```
# Auth
POST   /api/auth/register
POST   /api/auth/login
POST   /api/auth/forgot-password          (luôn trả 204, KHÔNG tiết lộ email có tồn tại hay không)
POST   /api/auth/reset-password           (token + mật khẩu mới)

# CV
GET    /api/me/cvs
POST   /api/me/cvs                        (multipart: file + Name + consent=true)
POST   /api/me/cvs/form                   (JSON CvForm → sinh DOCX)
DELETE /api/me/cvs/{id}
PATCH  /api/me/cvs/{id}/default

# Job
GET    /api/jobs                          (list, filter, pagination)
GET    /api/jobs/{id}
POST   /api/jobs                          (HR only)
PATCH  /api/jobs/{id}                     (HR only, owner)
POST   /api/jobs/{id}/close               (HR only, owner)

# Application
POST   /api/applications                  (candidate: apply)
GET    /api/me/applications               (candidate: xem hồ sơ mình đã nộp)
GET    /api/jobs/{jobId}/applications     (HR only, owner của job)
PATCH  /api/applications/{id}/status      (HR only)

# AI
POST   /api/ai/score-preview              (candidate: ĐỒNG BỘ, 200 OK, timeout 30s — ngoại lệ
                                           có chủ đích của ADR-2, xem architecture.md)
GET    /api/me/ai-quota                   (candidate: còn bao nhiêu lượt preview hôm nay)
POST   /api/screening-jobs                (HR: khởi chạy sàng lọc lô → 202 Accepted)
GET    /api/screening-jobs/{id}           (polling)
POST   /api/applications/{id}/questions   (HR: sinh câu hỏi phỏng vấn)

# Interview
POST   /api/applications/{id}/interviews  (HR: hẹn phỏng vấn)
POST   /api/interviews/{id}/evaluations   (HR: nhập đánh giá)
```

## 6. Contract giữa các module

| Từ | Đến | Interface | Ai implement |
|---|---|---|---|
| Recruitment.Application | AiScreening | `IApplicationScreeningTrigger` | AiScreening.Infrastructure |
| Recruitment.Application | Hạ tầng email | `IEmailSender` (SharedKernel) | Recruitment.Infrastructure (`SmtpEmailSender`) |
| Identity.Application | Hạ tầng email | `IEmailSender` (SharedKernel) | Recruitment.Infrastructure (`SmtpEmailSender`) |
| ATS.Api | Recruitment.Application | `IJobService`, `ICvService`, `IApplicationService` | Recruitment.Application |
| ATS.Api | AiScreening.Application | `IScoringService`, `IInterviewQuestionService` | AiScreening.Application |
| ATS.Api | Identity.Application | `IAuthService` | Identity.Application |
| ATS.Worker | AiScreening.Application | `IProcessScreeningHandler` | AiScreening.Application |

## 7. Quy ước

- Method async: hậu tố `Async` + `CancellationToken` cuối
- Trả `Task<T?>` khi có thể null (không throw NotFoundException — trả null hoặc `Result<T>`)
- Không dùng `dynamic`, không dùng `object` làm tham số
- DTO là `record` (immutable), Entity là `class` (có behavior)
- Không trả `IQueryable` ra khỏi Repository — trả `IReadOnlyList<T>` hoặc `T`
- Vượt hạn mức AI → `429 Too Many Requests`, body kèm `PreviewRemainingToday` và thời điểm reset
- Mọi response có điểm AI **phải kèm `AdapterUsed`**. Điểm từ `Keyword` và điểm từ `OpenAI` là
  hai thang khác nhau; giấu nguồn đi là để HR so sánh nhầm hai con số không cùng đơn vị

---

## 8. Chốt tuần 3 — contract chi tiết để 4 người làm song song

> Cả nhóm chốt ở buổi sync đầu tuần 3. Mục này **ghi đè** phần "phác thảo" ở mục 4–5 khi hai
> chỗ khác nhau. Đổi bất kỳ dòng nào dưới đây = báo cả nhóm trước (TV3 dựng UI theo đúng mục này).

### 8.1. Quy ước chung

- JSON **camelCase**; enum trả về dạng **chuỗi** (`"Applied"`, `"Open"`…); thời gian là
  `DateTimeOffset` ISO-8601 UTC.
- Lỗi luôn là **ProblemDetails** có thêm trường `code` (`validation` | `not_found` | `conflict` |
  `forbidden` | `unauthorized` | `quota_exceeded` | `external_service`). Ánh xạ status một chỗ:
  `ATS.Api/Http/ResultHttpExtensions.cs`.
- JWT: claim `sub` (user id), `email`, `name` (họ tên), `role` ∈ `Candidate` | `HR` | `Admin`.
  Hạn token: `Jwt:ExpiresMinutes` (mặc định 120). Thêm claim `sstamp` (security stamp): API so
  với `identity.users.security_stamp` ở **mọi request**; khoá tài khoản, đổi vai, đổi mật khẩu
  đều đổi stamp → token cũ nhận `401` ngay, không chờ hết hạn (`ITokenSessionValidator`). Policy: `CandidateOnly`, `HrOnly`, `AdminOnly`
  (`ATS.Api/Auth/AuthConventions.cs`).
- Bảng/cột **snake_case** tự động (`UseSnakeCaseNamingConvention`); mỗi
  `IEntityTypeConfiguration` chỉ đặt **tên bảng + schema** tường minh, ví dụ
  `builder.ToTable("cvs", AtsDbContext.RecruitmentSchema)`.
- Mỗi module tự đăng ký DI trong `XxxModule.AddXxxModule(...)`; endpoint trong
  `ATS.Api/Endpoints/XxxEndpoints.cs`. `Program.cs` đã nối sẵn, không ai cần sửa nó để thêm tính năng.

### 8.2. Contract liên module (đã có code)

| Interface | Đặt ở | Hiện thực | Ghi chú |
|---|---|---|---|
| `IApplicationScreeningTrigger` | `Recruitment.Application/Ports` | `AiScreening.Infrastructure` | Gọi sau khi nộp đơn thành công |
| `IApplicationScoreReader` | `Recruitment.Application/Ports` | `AiScreening.Infrastructure` | Recruitment ghép điểm vào danh sách xếp hạng |
| `IRecruitmentQueries` | `Recruitment.Application/Contracts` | `Recruitment.Infrastructure` | AiScreening đọc CV/JD qua đây, **không** đọc bảng `recruitment.*` trực tiếp. `JobSnapshot.IsExpired` chỉ để chặn preview, không vào prompt hay khoá cache |
| `IProcessScreeningHandler` | `AiScreening.Application/Abstractions` | `AiScreening.Application` | Worker gọi cho mỗi `ScreeningTask` |
| `ICvTextExtractor` | `Recruitment.Domain/Ports` | `Recruitment.Infrastructure/Shared` | Trích text **đồng bộ lúc upload**, lưu `cvs.extracted_text` |

`Recruitment` đăng ký bản NoOp của hai port đầu bằng `TryAdd`; `AiScreening` đăng ký **sau** và
ghi đè bằng adapter thật. Nhờ vậy mỗi nhánh feature tự build/test được.

### 8.3. Endpoint và DTO

**Auth / Identity — TV2**

| Method | Route | Quyền | Request → Response |
|---|---|---|---|
| POST | `/api/auth/register` | ẩn danh | `RegisterRequest(Email, Password, FullName, Role)` — `Role` ∈ `Candidate`/`HR` → `200 AuthResponse`; trùng email `409` |
| POST | `/api/auth/login` | ẩn danh | `LoginRequest(Email, Password)` → `200 AuthResponse`; sai `401` |
| POST | `/api/auth/forgot-password` | ẩn danh | `ForgotPasswordRequest(Email)` → **luôn `204`**. Mail chứa link `{Web:BaseUrl}/reset-password?token=...` |
| POST | `/api/auth/reset-password` | ẩn danh | `ResetPasswordRequest(Token, NewPassword)` → `204`; token sai/hết hạn/đã dùng `400` |
| GET | `/api/me` | đăng nhập | → `MeDto(UserId, Email, FullName, Role)` |
| GET | `/api/admin/users` | Admin | → `UserDto[]` |
| PATCH | `/api/admin/users/{id}` | Admin | `UpdateUserRequest(IsActive?, Role?)` → `204` |

`AuthResponse(AccessToken, ExpiresAt, UserId, Email, FullName, Role)` ·
`UserDto(Id, Email, FullName, Role, IsActive, CreatedAt)` · mật khẩu tối thiểu 8 ký tự.

**CV — TV2**

| Method | Route | Quyền | Request → Response |
|---|---|---|---|
| GET | `/api/me/cvs` | Candidate | → `CvDto[]` |
| POST | `/api/me/cvs` | Candidate | multipart `file` + `name` + `consent=true` (pdf/docx, ≤ 5 MB) → `201 CvDto`; thiếu `consent` → `400` (FR-23). CV đầu tiên tự thành mặc định |
| POST | `/api/me/cvs/form` | Candidate | JSON `CvForm` (gồm `consent`) → `201 CvDto` (file DOCX do máy chủ sinh, lưu như CV tải lên). Dữ liệu sai → `400`; HR/Admin → `403` |
| DELETE | `/api/me/cvs/{id}` | Candidate | → `204`; CV đã dùng để nộp đơn → `409` |
| PATCH | `/api/me/cvs/{id}/default` | Candidate | → `204` |
| GET | `/api/me/cvs/{id}/file` | Candidate (CV của mình) | → file gốc; CV của người khác `404` |

`CvDto(Id, Name, FileType, FileSizeKb, IsDefault, UploadedAt, HasText)` — `HasText=false` khi
không trích được chữ.

`CvForm(Name, FullName, Email, Phone, Address?, DateOfBirth?, Objective?, Education[], Experience[], Skills?, Certificates?, Consent)`
— `Education(School, Major?, Period?, Description?)`, `Experience(Company, Position, Period?, Description?)`.

| Trường | Bắt buộc | Giới hạn |
|---|---|---|
| `Name` (tên CV), `FullName` | Có | 200 / 100 ký tự |
| `Email` | Có | ≤ 254; chữ, số, `. _ + -` và `@` |
| `Phone` | Có | số Việt Nam `0…` / `+84…`, ≤ 20 ký tự |
| `Address`, `DateOfBirth` (`yyyy-MM-dd`) | Không | 200 ký tự; 1900-01-01 → hôm nay |
| `Objective` | Không | 1000 ký tự, nhiều dòng |
| `Education`, `Experience` | Không | ≤ 10 / ≤ 15 mục; `School`, `Company`, `Position` bắt buộc trong mục, ≤ 200; `Major` ≤ 200; `Period` ≤ 50; `Description` ≤ 1000 / ≤ 2000, nhiều dòng |
| `Skills`, `Certificates` | Không | chuỗi mỗi dòng một mục: ≤ 50 dòng × 100 ký tự / ≤ 20 dòng × 200 ký tự |

Trường một dòng không nhận xuống dòng; mọi trường không nhận ký tự điều khiển hay ký tự XML không chứa được.
Port sinh file: `Recruitment.Domain.Ports.ICvDocumentWriter` (adapter OpenXml). Form không được lưu và không ghi log.

**Job — TV2**

| Method | Route | Quyền | Request → Response |
|---|---|---|---|
| GET | `/api/jobs?search=&location=&employmentType=&page=1&pageSize=20` | ẩn danh | → `PagedResult<JobDto>` — chỉ tin `Open` chưa quá hạn |
| GET | `/api/jobs/{id}` | ẩn danh (tin Open) / HR chủ tin / Candidate đã nộp (tin Closed) | → `JobDto` |
| GET | `/api/jobs/{id}/related?take=5` | ai xem được tin `{id}` | → `JobDto[]` (`take` 1–20); xem mục 8.4 |
| GET | `/api/me/saved-jobs` | Candidate | → `SavedJobDto[]`, lưu gần nhất trước |
| PUT | `/api/me/saved-jobs/{jobId}` | Candidate | → `204` (lưu lại vẫn `204`); tin không xem được `404` |
| DELETE | `/api/me/saved-jobs/{jobId}` | Candidate | → `204` (chưa lưu vẫn `204`) |
| GET | `/api/jobs/{id}/hr` | Candidate xem được tin | → `JobHrDto`; tin không xem được `404` |
| GET | `/api/me/followed-hrs` | Candidate | → `FollowedHrDto[]`, theo dõi gần nhất trước |
| GET | `/api/me/followed-hrs/jobs?page=1&pageSize=20` | Candidate | → `PagedResult<FollowedHrJobDto>` — tin `Open` chưa quá hạn của các HR đang theo dõi, mới đăng trước |
| PUT | `/api/me/followed-hrs/{hrId}` | Candidate | → `204` (theo dõi lại vẫn `204`); `hrId` không tồn tại `404` |
| DELETE | `/api/me/followed-hrs/{hrId}` | Candidate | → `204` (chưa theo dõi vẫn `204`) |
| GET | `/api/jobs/{id}/image` | cùng quyền với `GET /api/jobs/{id}` | → file ảnh + `ETag`; không xem được hoặc không có ảnh `404` |
| PUT | `/api/jobs/{id}/image` | HR chủ tin | `multipart/form-data`: `file` → `204` (tải lên hoặc thay) |
| DELETE | `/api/jobs/{id}/image` | HR chủ tin | → `204` (không có ảnh vẫn `204`) |
| GET | `/api/hr/jobs` | HR | → `JobDto[]` của chính HR, mọi trạng thái; tin `Open` có `IsExpired = true` được UI ghi "Hết hạn" |
| POST | `/api/jobs` | HR | `CreateJobRequest(Title, Description, Requirements, Location, EmploymentType, Publish, Benefits?, Deadline?)` → `201 JobDto` |
| PATCH | `/api/jobs/{id}` | HR chủ tin | `UpdateJobRequest(Title?, Description?, Requirements?, Location?, EmploymentType?, Benefits?, Deadline?, ClearDeadline)` → `200 JobDto` |
| POST | `/api/jobs/{id}/publish` | HR chủ tin | → `204` (Draft → Open) |
| POST | `/api/jobs/{id}/close` | HR chủ tin | → `204` |

`JobDto(Id, Title, Description, Requirements, Location, EmploymentType, Status, PostedAt, ClosedAt, ApplicationCount, Benefits, Deadline, IsExpired, ImageVersion?)` ·
`SavedJobDto(JobId, Title, Location, EmploymentType, Status, Deadline, IsExpired, CanView, SavedAt, ImageVersion?)` ·
`JobHrDto(HrId, FullName, IsFollowed)` · `FollowedHrDto(HrId, FullName, FollowedAt)` · `FollowedHrJobDto(HrId, Job: JobDto)` ·
`PagedResult<T>(Items, Total, Page, PageSize)` · `EmploymentType` ∈ `FullTime`/`PartTime`/`Internship`/`Contract`.

**Ứng tuyển + phỏng vấn — TV2**

| Method | Route | Quyền | Request → Response |
|---|---|---|---|
| POST | `/api/applications` | Candidate | `ApplyRequest(JobId, CvId, KeepForFuture = false)` → `201 ApplicationDto`; đã nộp tin này `409`; tin không Open hoặc quá hạn `400` |
| GET | `/api/me/applications` | Candidate | → `ApplicationDto[]` |
| DELETE | `/api/applications/{id}/keep-consent` | Candidate chủ đơn | → `204`: rút đồng ý giữ hồ sơ 12 tháng; đơn của người khác `404` |
| GET | `/api/jobs/{jobId}/applications?status=&page=1&pageSize=50` | HR chủ tin | → `PagedResult<RankedApplicationDto>` (tối đa 200/trang), nhóm theo **tầng điểm** trước (AI > Ngữ nghĩa > Từ khoá) rồi điểm giảm dần, **chưa chấm ở cuối** (RB9) |
| GET | `/api/applications/{id}` | HR chủ tin / Candidate chủ đơn | → `ApplicationDetailDto` |
| GET | `/api/applications/{id}/cv-file` | HR chủ tin / Candidate chủ đơn | → file gốc |
| PATCH | `/api/applications/{id}/status` | HR chủ tin | `ChangeStatusRequest(Status, Note?, RejectionReason?, NotifyCandidate = false)` → `204`; chuyển sai luật hoặc lý do sai `400`. Lý do chỉ dùng với `Rejected`; email chỉ gửi với `Hired`/`Rejected` |
| POST | `/api/applications/{id}/send-result` | HR chủ tin | → `204`: gửi email kết quả chưa gửi được; đơn chưa kết thúc hoặc đã ẩn danh `400`, đã gửi `409`, SMTP lỗi `502` |
| POST | `/api/applications/{id}/interviews` | HR chủ tin | `ScheduleInterviewRequest(ScheduledAt, Mode, LocationOrLink, InterviewerName)` → `201 InterviewDto` |
| GET | `/api/applications/{id}/interviews` | HR chủ tin / Candidate chủ đơn | → `InterviewDto[]`; `Evaluation` chỉ trả cho HR chủ tin, Candidate luôn nhận `null` |
| GET | `/api/hr/interviews` | HR | → `InterviewListItemDto[]` (lịch sắp tới của HR) |
| POST | `/api/interviews/{id}/resend-invite` | HR chủ tin | → `204`; SMTP vẫn lỗi `502` |
| POST | `/api/interviews/{id}/evaluations` | HR chủ tin | `SubmitEvaluationRequest(Rating 1–5, Comment, Recommendation)` → `201 EvaluationDto` |

- `ApplicationDto(Id, JobId, JobTitle, CvId, CvName, Status, AppliedAt, AiScore, AiSummary, AiAdapterUsed, ScreeningStatus, KeepForFuture, ViewedAt, RejectionReason)`
- `RankedApplicationDto(Id, CandidateName, CvId, CvName, Status, AppliedAt, AiScore, AiSummary, AiAdapterUsed, ScreeningStatus, IsAnonymized)`
- `ApplicationDetailDto(Id, JobId, JobTitle, CandidateName, CandidateEmail, CvId, CvName, Status, HrNote, AppliedAt, UpdatedAt, AiScore, AiSummary, AiAdapterUsed, ScreeningStatus, CandidateLastActiveAt, CandidateRecentlyActive, IsAnonymized, RejectionReason, ResultEmailSentAt)` — `ResultEmailSentAt` chỉ có với HR; `IsAnonymized = true`: hồ sơ quá hạn lưu trữ (UC-13), không còn tên, email, CV
- `InterviewDto(Id, ApplicationId, ScheduledAt, Mode, LocationOrLink, InterviewerName, Status, EmailSent, Evaluation)` — `Mode` ∈ `online`/`onsite`, `Status` ∈ `Scheduled`/`Done`/`Cancelled`
- `InterviewListItemDto(Id, ApplicationId, JobTitle, CandidateName, ScheduledAt, Mode, Status, EmailSent)`
- `EvaluationDto(Id, Rating, Comment, Recommendation, CreatedAt)` — `Recommendation` ∈ `Hire`/`Reject`/`Consider`
- Luật chuyển trạng thái: `Applied→Screening→Interview→Hired`, từ mọi trạng thái chưa kết thúc
  sang `Rejected`; không nhảy cóc. Hẹn phỏng vấn tự đưa đơn `Applied`/`Screening` sang `Interview`.
- Email mời phỏng vấn gửi **sau** khi lưu, **ngoài** transaction; lỗi SMTP → `EmailSent=false`, vẫn `201`.

**AI**

| Method | Route | Quyền | Request → Response |
|---|---|---|---|
| POST | `/api/ai/score-preview` | Candidate (CV của mình, tin Open chưa quá hạn) | `ScorePreviewRequest(CvId, JobId)` → `200 ScorePreviewResponse`; hết lượt `429` (body có `previewRemainingToday`, `resetsAt`) |
| GET | `/api/me/ai-quota` | đăng nhập | → `QuotaDto(PreviewUsedToday, PreviewLimitPerDay, PreviewRemainingToday, BatchUsedToday, BatchLimitPerDay, ResetsAt)` |
| POST | `/api/screening-jobs` | HR chủ tin | `StartScreeningRequest(JobId)` → `202 ScreeningJobDto` |
| GET | `/api/screening-jobs/{id}` | HR | → `ScreeningJobDto` |
| GET | `/api/jobs/{jobId}/screening-jobs/latest` | HR chủ tin | → `ScreeningJobDto` hoặc `404` (UI nối lại thanh tiến độ sau khi rời trang) |
| GET | `/api/jobs/{jobId}/scoring-log?page=1&pageSize=50` | HR chủ tin / Admin | → `ScoringLogPage(Items, Total, Page, PageSize)`, mới nhất trước (FR-19) |
| GET | `/api/applications/{id}/ai-score` | HR chủ tin / Candidate chủ đơn | → `AiScoreDto` |
| POST | `/api/applications/{id}/questions` | HR chủ tin | → `InterviewQuestionDto[]` (sinh, **chưa lưu**) |
| PUT | `/api/interviews/{id}/questions` | HR chủ tin | `SaveQuestionsRequest(Questions)` → `204` |
| GET | `/api/interviews/{id}/questions` | HR chủ tin | → `InterviewQuestionDto[]` |

- `ScorePreviewResponse(Score, Summary, Strengths, Gaps, AdapterUsed, CacheHit, PreviewRemainingToday, Guidance)`
- `FitGuidanceDto(Level, RecommendThreshold, KeywordStuffingSuspected, RepeatedSkills)` — `Level` ∈ `Strong` (≥ 75) / `Partial` (50–74) / `Low` (< 50). Thêm cuối record nên client cũ đọc JSON vẫn chạy.
- `ScreeningJobDto(Id, JobId, TargetCount, DoneCount, FailedCount, Status, StartedAt, FinishedAt)` — `Status` ∈ `Queued`/`Running`/`Done`/`Cancelled`
- `AiScoreDto(ApplicationId, Score, Summary, Strengths, Gaps, AdapterUsed, ScreeningStatus, ScoredAt)`
- `InterviewQuestionDto(Category, Question, Source)`
- `ScoringLogDto(Id, CreatedAt, Kind, ApplicationId, CvHash, CacheHit, AdapterUsed, ModelVersion, PromptVersion, Score, AppliedToApplication, PreviousScore, PreviousAdapterUsed)` — `Kind` ∈ `Preview`/`Batch`/`AutoOnApply`. Không trả `user_id`, `cv_id`: HR không được biết ứng viên **chưa nộp** nào đã xem trước.
- `AdapterUsed` ∈ `OpenAI` | `Embedding` | `Keyword` | `Fake`.

**Báo cáo — TV1**

| Method | Route | Quyền | Response |
|---|---|---|---|
| GET | `/api/reports/dashboard` | HR (tin của mình) / Admin (toàn hệ thống) | `DashboardDto` |
| GET | `/api/reports/preview-outcomes` | như trên | `PreviewOutcomeDto(WindowHours, Applied, AppliedWithOtherCv, NotApplied, Pending, Excluded, ChangedDecisionRate)` (FR-20, QĐ-D4) |

`DashboardDto(TotalJobs, OpenJobs, TotalApplications, ApplicationsByStatus, HiredRate, TopJobs, Ai)` —
`OpenJobs` là tin `Open` chưa quá hạn (ngày theo giờ Việt Nam); `TotalJobs` vẫn gồm tin quá hạn ·
`ApplicationsByStatus`: map trạng thái → số đơn; `TopJobs`: `[{JobId, Title, ApplicationCount}]` (5 tin);
`Ai`: `{ScoredCount, FailedCount, CacheEntries, CacheHits, CacheHitRate, ByAdapter}`.

### 8.4. Ghi chú hiện thực Identity + Recruitment (TV2, tuần 3–8)

Route và **tên trường DTO ở 8.3 giữ nguyên**. Những chỗ dưới đây là phần 8.3 chưa nói rõ, hoặc
lệch so với phác thảo ở mục 2.1/2.3 — đã ghi lại để người review và TV3 không phải đoán.

**Port (lệch so với mục 2.1 / 2.3)**

| Port | Thay đổi | Lý do |
|---|---|---|
| `ITokenIssuer.IssueAccessToken(User)` | trả `AccessToken(Value, ExpiresAt)` thay vì `string` | `AuthResponse` cần `ExpiresAt` |
| `IUserRepository` | thêm `ListAsync` | màn quản trị user |
| `IPasswordResetTokenRepository` | bỏ `MarkUsedAsync` (thay bằng hành vi `token.MarkUsed(now)`); `InvalidateAllForUserAsync(userId, now, ct)` | entity tự giữ luật "dùng một lần" |
| Repository Recruitment | bỏ `UpdateAsync`/`UpdateStatusAsync`; thêm `GetByIdsAsync`, `ExistsAsync`, `AnyUsingCvAsync`, `CountByJobsAsync`, `SearchOpenAsync`, `ListByOwnerAsync`, `ListUpcomingForHrAsync`; thêm `IHrProfileRepository`, `IEvaluationRepository` | entity EF được theo dõi → sửa bằng hành vi của entity + `IUnitOfWork.SaveChangesAsync`; tra theo lô tránh N+1. Bản chốt: `Recruitment.Domain/Ports/RepositoryPorts.cs` |

**Port nối Identity ↔ Recruitment (mới)** — Domain/Application của hai module KHÔNG tham chiếu
nhau; chỉ `Recruitment.Infrastructure` tham chiếu `Identity.Application`.

| Interface | Đặt ở | Hiện thực | Dùng khi |
|---|---|---|---|
| `IUserProfileProvisioner` | `Identity.Application/Ports` | `Recruitment.Infrastructure/CrossModule` | Đăng ký Candidate/HR → tạo `candidates`/`hr_profiles` trong **cùng** `SaveChanges` với user |
| `IUserDirectory` | `Recruitment.Application/Ports` | `Recruitment.Infrastructure/CrossModule` | Lấy email đăng nhập (mail mời phỏng vấn, `CandidateEmail`) |

**Service**: `IAuthService` (register/login/forgot/reset/me) và `IUserAdminService` (list, PATCH
user) tách riêng; `IJobService`, `ICvService`, `IApplicationService`, `IInterviewService` ở
`Recruitment.Application/Contracts/RecruitmentServices.cs`.

**Hành vi chưa ghi ở 8.3**

- `JobDto.PostedAt` có thể `null` (tin `Draft`). `CreateJobRequest.Requirements`/`Location` không bắt buộc.
- `GET /api/jobs/{id}`: tin `Draft`/`Closed` mà người gọi không phải chủ tin → `404` (không lộ tin nháp). Ngoại lệ:
  Candidate đã nộp đơn vào tin `Closed` vẫn nhận `200` để mở lại từ "Hồ sơ đã nộp"; nộp đơn vào tin đó vẫn `400`.
- Không phải chủ tin → `403`; CV/đơn của người khác khi ứng viên thao tác → `404` (không xác nhận tồn tại).
- Nộp đơn: CV không thuộc ứng viên → `404`; tin không tồn tại `404`; tin `Draft`/`Closed`/quá hạn → `400`.
- **Hạn ứng tuyển và quyền lợi** (đều không bắt buộc; `null` = không có). `Deadline` là ngày `yyyy-MM-dd`, tính đến
  **hết ngày theo giờ Việt Nam (UTC+7)**. Quá hạn: `IsExpired = true`, `Status` **vẫn là `Open`**; tin không còn trong
  `GET /api/jobs`, nộp đơn `400`, `score-preview` `404`. `GET /api/jobs/{id}` vẫn trả tin (ai có link đều xem được);
  HR vẫn sàng lọc đơn đã nhận.
- `PATCH`: `Benefits`/`Deadline` = `null` là giữ nguyên; `Benefits = ""` là xoá; `ClearDeadline = true` là xoá hạn.
  Đặt hạn **mới** ở quá khứ → `400` (giữ nguyên hạn đã qua thì vẫn sửa được nội dung khác). `publish` tin nháp đã quá hạn → `400`.
- **Tin đã lưu**: chỉ lưu được tin mình đang xem được. Tin đã lưu rồi đóng hoặc quá hạn **vẫn nằm trong danh sách**
  (UI ghi "Đã đóng" / "Hết hạn"). `SavedJobDto` không có mô tả/yêu cầu/quyền lợi; `CanView = false` là tin đã đóng
  mà ứng viên chưa nộp (`GET /api/jobs/{id}` vẫn `404`).
- **Việc làm liên quan** (không dùng AI): chỉ tin `Open` chưa quá hạn, không gồm tin đang xem. Thứ tự: cùng hình
  thức → cùng địa điểm (không phân biệt hoa thường) → nhiều từ chung ở tiêu đề + yêu cầu → mới đăng hơn. Tin không
  khớp gì vẫn có thể xuất hiện ở cuối. DB chỉ trả tối đa 100 tin (cùng hình thức → cùng địa điểm → mới hơn) để
  xếp theo từ khoá, nên tin cũ trùng từ khoá nằm ngoài 100 tin này không được gợi ý.
- **Theo dõi HR** (theo người đăng tin; hệ thống chưa có công ty): `HrId` = `hr_profiles.id` — không lộ user id hay email
  của HR. Không gửi email hay thông báo.
- **Ảnh tin** (mỗi tin một ảnh): PNG, JPEG, WebP, tối đa 2 MB; loại file suy từ **nội dung** (chữ ký đầu file), bỏ qua tên
  và `Content-Type` client gửi; tên lưu do server đặt. Sai loại / quá cỡ → `400`. Tin `Closed`: không tải/thay (`400`),
  vẫn xoá được. `ImageVersion` đổi mỗi lần thay ảnh, `null` = không có ảnh; `SavedJobDto` chỉ có khi tin còn `Open`.
  Trả ảnh kèm `Cache-Control: private, no-cache` + `nosniff`, nên tin vừa đóng thì người hết quyền nhận `404`.
- **Metadata ảnh**: máy chủ xoá trước khi lưu — EXIF (gồm GPS), XMP, IPTC, comment, thumbnail nhúng, dữ liệu nối sau
  ảnh (ảnh phụ, video của ảnh chuyển động). Chỉ giữ phần cần để vẽ ảnh, hồ sơ màu ICC, và một khối EXIF **chỉ có thẻ
  Orientation** khi ảnh gốc có xoay, nên ảnh hiển thị như trước. File hỏng cấu trúc (cụt, sai độ dài, PNG sai CRC,
  thiếu dữ liệu ảnh) → `400`. Không giải mã điểm ảnh: dữ liệu nén hỏng vẫn được nhận; chữ, biển hiệu nhìn thấy trong
  ảnh không đổi. Ảnh tải lên **trước** khi có bước này vẫn còn metadata cho tới khi HR tải lại.
- **Web proxy ảnh**: `GET /job-images/{jobId}?v={ImageVersion}` trên `ATS.Web` chuyển tiếp ẩn danh tới API (trình duyệt
  có thể không tới được API), nên chỉ ra ảnh của tin `Open`. Ảnh tin `Draft`/`Closed` cho người được xem thì Web tải
  bằng token của phiên rồi nhúng `data:`.
- Đăng nhập tài khoản bị khoá → `401` (thông báo riêng "Tài khoản đã bị khoá" — chỉ hiện sau khi mật khẩu đúng).
- `POST /api/me/delete` (Candidate, UC-12): `DeleteAccountRequest(Password)` → `200 DeleteAccountResponse(CvCount, ApplicationCount)`;
  sai mật khẩu `400`; vai khác `403`. Thành công thì token đang dùng bị thu hồi (đổi `security_stamp`).
  Sau UC-12: `ApplicationDetailDto.CandidateEmail` = `null`, `CandidateName` = "Ứng viên đã xoá dữ liệu",
  `CvName` = "CV đã xoá", tải CV trả `404`.
- `ApplicationDetailDto.HrNote` = `null` khi người xem là ứng viên.
- `ApplicationDetailDto.CandidateLastActiveAt` / `CandidateRecentlyActive` (NC-11) = `null` khi người xem là
  ứng viên. Là lần gần nhất ứng viên **nộp đơn hoặc tải CV** (không tính HR đổi trạng thái);
  `CandidateRecentlyActive` = trong 30 ngày. Chỉ hiển thị — **không** tham gia thứ tự xếp hạng
  (thứ tự chỉ theo điểm AI có nhãn nguồn, để HR luôn giải thích được). HR chỉ thấy một mốc thời
  gian, không thấy ứng viên nộp tin nào khác (tối thiểu hoá dữ liệu, NĐ 356/2025).
- `ScheduleInterviewRequest.ScheduledAt` phải ở tương lai; `Mode` không phân biệt hoa thường, trả về chữ thường.
- `POST /api/interviews/{id}/evaluations`: buổi đã có đánh giá → `409`; buổi không còn `Scheduled` → `400`.
- Admin không tự khoá / tự hạ vai chính mình (`400`). Admin đổi vai Candidate ↔ HR → tạo hồ sơ tương ứng nếu chưa có.
- Admin đầu tiên: `Seed:AdminEmail` + `Seed:AdminPassword` (+ tuỳ chọn `Seed:AdminFullName`), chỉ khi `Database:AutoMigrate=true`.

**Dữ liệu (cho TV1 cập nhật `database-design.md` và migration)**

- `identity.users.role` lưu **tên enum** (`Candidate` | `Hr` | `Admin`) theo quy ước "enum lưu chuỗi đúng tên
  enum"; chuỗi `"HR"` chỉ xuất hiện ở API/JWT. SQL báo cáo lọc HR phải dùng `'Hr'`.
- Cột thêm so với ERD: `jobs.created_at`, `interviews.email_sent`, `interviews.created_at`, `users.full_name`.
- Index: `ix_cvs_default` (partial unique `WHERE is_default`), unique `(job_id, candidate_id)` trên
  `applications`, unique `evaluations.interview_id`, unique `candidates.user_id`, `hr_profiles.user_id`.
- Không có FK chéo schema `recruitment.* → identity.users` (giữ ranh giới module).
