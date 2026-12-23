using System.Globalization;
using System.Net.Http.Headers;
using ATS.Web.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace ATS.Web.Services;

// Moi lop o day tuong ung mot nhom endpoint trong docs/contracts.md muc 8.3.
// Giu MONG: khong logic nghiep vu, chi ghep URL va kieu du lieu.

public sealed class AuthApi(ApiClient api, AuthSession session)
{
    public async Task<ApiResult> LoginAsync(LoginRequest request)
    {
        var result = await api.PostAsync<AuthResponse>("api/auth/login", request);
        if (result is { IsSuccess: true, Value: { } auth })
        {
            await session.SignInAsync(auth);
        }

        return result;
    }

    public async Task<ApiResult> RegisterAsync(RegisterRequest request)
    {
        var result = await api.PostAsync<AuthResponse>("api/auth/register", request);
        if (result is { IsSuccess: true, Value: { } auth })
        {
            await session.SignInAsync(auth);
        }

        return result;
    }

    public Task<ApiResult> ForgotPasswordAsync(string email)
        => api.PostAsync("api/auth/forgot-password", new ForgotPasswordRequest(email));

    public Task<ApiResult> ResetPasswordAsync(string token, string newPassword)
        => api.PostAsync("api/auth/reset-password", new ResetPasswordRequest(token, newPassword));

    /// <summary>UC-12: xoa tai khoan + du lieu ca nhan. Thanh cong thi dang xuat ngay — token da bi thu hoi.</summary>
    public async Task<ApiResult<DeleteAccountResponse>> DeleteMyAccountAsync(string password)
    {
        var result = await api.PostAsync<DeleteAccountResponse>("api/me/delete", new DeleteAccountRequest(password));
        if (result.IsSuccess)
        {
            await session.SignOutAsync();
        }

        return result;
    }
}

public sealed class CvApi(ApiClient api)
{
    /// <summary>Gioi han 5 MB — trung voi API (contracts.md 8.3) de bao loi som, khoi upload thua.</summary>
    public const long MaxFileBytes = 5 * 1024 * 1024;

    public Task<ApiResult<List<CvDto>>> ListAsync() => api.GetAsync<List<CvDto>>("api/me/cvs");

    public async Task<ApiResult<CvDto>> UploadAsync(IBrowserFile file, string name, bool consent, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        using var content = new MultipartFormDataContent();
        var stream = new StreamContent(file.OpenReadStream(MaxFileBytes, ct));
        stream.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
        content.Add(stream, "file", file.Name);
        content.Add(new StringContent(name), "name");
        content.Add(new StringContent(consent ? "true" : "false"), "consent");

        return await api.PostContentAsync<CvDto>("api/me/cvs", content, ct);
    }

    public Task<ApiResult<CvDto>> CreateAsync(CvBuilderForm form) => api.PostAsync<CvDto>("api/me/cvs/form", form);

    public Task<ApiResult> DeleteAsync(Guid id) => api.DeleteAsync($"api/me/cvs/{id}");

    public Task<ApiResult> SetDefaultAsync(Guid id) => api.PatchAsync($"api/me/cvs/{id}/default", null);

    public Task<ApiResult<DownloadedFile>> DownloadAsync(Guid id) => api.DownloadAsync($"api/me/cvs/{id}/file");
}

public sealed class JobApi(ApiClient api)
{
    public Task<ApiResult<PagedResult<JobDto>>> SearchAsync(
        string? search, string? location, string? employmentType, int page, int pageSize = 10)
    {
        var query = new List<string>
        {
            $"page={page.ToString(CultureInfo.InvariantCulture)}",
            $"pageSize={pageSize.ToString(CultureInfo.InvariantCulture)}",
        };
        AddIfPresent(query, "search", search);
        AddIfPresent(query, "location", location);
        AddIfPresent(query, "employmentType", employmentType);

        return api.GetAsync<PagedResult<JobDto>>($"api/jobs?{string.Join('&', query)}");
    }

    public Task<ApiResult<JobDto>> GetAsync(Guid id) => api.GetAsync<JobDto>($"api/jobs/{id}");

    public Task<ApiResult<List<JobDto>>> ListMineAsync() => api.GetAsync<List<JobDto>>("api/hr/jobs");

    public Task<ApiResult<List<JobDto>>> RelatedAsync(Guid id) => api.GetAsync<List<JobDto>>($"api/jobs/{id}/related?take=5");

    public Task<ApiResult<List<SavedJobDto>>> ListSavedAsync() => api.GetAsync<List<SavedJobDto>>("api/me/saved-jobs");

    public Task<ApiResult> SaveAsync(Guid jobId) => api.PutAsync($"api/me/saved-jobs/{jobId}", null);

    public Task<ApiResult> UnsaveAsync(Guid jobId) => api.DeleteAsync($"api/me/saved-jobs/{jobId}");

    public Task<ApiResult<JobHrDto>> GetHrAsync(Guid jobId) => api.GetAsync<JobHrDto>($"api/jobs/{jobId}/hr");

    public Task<ApiResult<List<FollowedHrDto>>> ListFollowedHrsAsync()
        => api.GetAsync<List<FollowedHrDto>>("api/me/followed-hrs");

    public Task<ApiResult<PagedResult<FollowedHrJobDto>>> ListFollowedHrJobsAsync(int page, int pageSize)
        => api.GetAsync<PagedResult<FollowedHrJobDto>>(string.Create(
            CultureInfo.InvariantCulture, $"api/me/followed-hrs/jobs?page={page}&pageSize={pageSize}"));

    public Task<ApiResult> FollowHrAsync(Guid hrId) => api.PutAsync($"api/me/followed-hrs/{hrId}", null);

    public Task<ApiResult> UnfollowHrAsync(Guid hrId) => api.DeleteAsync($"api/me/followed-hrs/{hrId}");

    /// <summary>Gioi han 2 MB — trung voi API.</summary>
    public const long MaxImageBytes = 2 * 1024 * 1024;

    public async Task<ApiResult> UploadImageAsync(Guid jobId, IBrowserFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(file.OpenReadStream(MaxImageBytes)), "file", file.Name);
        return await api.PutContentAsync($"api/jobs/{jobId}/image", content);
    }

    public Task<ApiResult> RemoveImageAsync(Guid jobId) => api.DeleteAsync($"api/jobs/{jobId}/image");

    /// <summary>
    /// Dia chi anh cho the img. Tin Open di qua proxy cong khai cua Web; tin khac thi trinh duyet khong gui
    /// duoc JWT, nen tai bang token cua phien roi nhung thang (data:). Null = khong co anh / khong duoc xem.
    /// </summary>
    public async Task<string?> ImageSrcAsync(JobDto job)
    {
        ArgumentNullException.ThrowIfNull(job);

        if (job.ImageVersion is not { } version)
        {
            return null;
        }

        if (job.Status == "Open")
        {
            return Labels.JobImageUrl(job.Id, version);
        }

        return (await api.DownloadAsync($"api/jobs/{job.Id}/image")).Value is { } file
            ? $"data:{file.ContentType};base64,{Convert.ToBase64String(file.Content)}"
            : null;
    }

    public Task<ApiResult<JobDto>> CreateAsync(CreateJobRequest request) => api.PostAsync<JobDto>("api/jobs", request);

    public Task<ApiResult<JobDto>> UpdateAsync(Guid id, UpdateJobRequest request)
        => api.PatchAsync<JobDto>($"api/jobs/{id}", request);

    public Task<ApiResult> PublishAsync(Guid id) => api.PostAsync($"api/jobs/{id}/publish", null);

    public Task<ApiResult> CloseAsync(Guid id) => api.PostAsync($"api/jobs/{id}/close", null);

    private static void AddIfPresent(List<string> query, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query.Add($"{key}={Uri.EscapeDataString(value.Trim())}");
        }
    }
}

public sealed class ApplicationApi(ApiClient api)
{
    public Task<ApiResult<ApplicationDto>> ApplyAsync(Guid jobId, Guid cvId, bool keepForFuture)
        => api.PostAsync<ApplicationDto>("api/applications", new ApplyRequest(jobId, cvId, keepForFuture));

    /// <summary>FR-23: rut dong y giu ho so 12 thang.</summary>
    public Task<ApiResult> WithdrawKeepConsentAsync(Guid id) => api.DeleteAsync($"api/applications/{id}/keep-consent");

    public Task<ApiResult<List<ApplicationDto>>> ListMineAsync()
        => api.GetAsync<List<ApplicationDto>>("api/me/applications");

    public Task<ApiResult<PagedResult<RankedApplicationDto>>> ListForJobAsync(Guid jobId, string? status, int page, int pageSize)
    {
        var url = string.Create(CultureInfo.InvariantCulture, $"api/jobs/{jobId}/applications?page={page}&pageSize={pageSize}");
        return api.GetAsync<PagedResult<RankedApplicationDto>>(
            string.IsNullOrEmpty(status) ? url : $"{url}&status={Uri.EscapeDataString(status)}");
    }

    public Task<ApiResult<ApplicationDetailDto>> GetAsync(Guid id)
        => api.GetAsync<ApplicationDetailDto>($"api/applications/{id}");

    public Task<ApiResult> ChangeStatusAsync(Guid id, ChangeStatusRequest request)
        => api.PatchAsync($"api/applications/{id}/status", request);

    public Task<ApiResult> SendResultEmailAsync(Guid id) => api.PostAsync($"api/applications/{id}/send-result", null);

    public Task<ApiResult<DownloadedFile>> DownloadCvAsync(Guid id)
        => api.DownloadAsync($"api/applications/{id}/cv-file");
}

public sealed class InterviewApi(ApiClient api)
{
    public Task<ApiResult<InterviewDto>> ScheduleAsync(Guid applicationId, ScheduleInterviewRequest request)
        => api.PostAsync<InterviewDto>($"api/applications/{applicationId}/interviews", request);

    public Task<ApiResult<List<InterviewDto>>> ListForApplicationAsync(Guid applicationId)
        => api.GetAsync<List<InterviewDto>>($"api/applications/{applicationId}/interviews");

    public Task<ApiResult<List<InterviewListItemDto>>> ListMineAsync()
        => api.GetAsync<List<InterviewListItemDto>>("api/hr/interviews");

    public Task<ApiResult> ResendInviteAsync(Guid interviewId)
        => api.PostAsync($"api/interviews/{interviewId}/resend-invite", null);

    public Task<ApiResult<EvaluationDto>> EvaluateAsync(Guid interviewId, SubmitEvaluationRequest request)
        => api.PostAsync<EvaluationDto>($"api/interviews/{interviewId}/evaluations", request);
}

public sealed class AiApi(ApiClient api)
{
    public Task<ApiResult<ScorePreviewResponse>> PreviewAsync(Guid cvId, Guid jobId, CancellationToken ct)
        => api.PostAsync<ScorePreviewResponse>("api/ai/score-preview", new ScorePreviewRequest(cvId, jobId), ct);

    public Task<ApiResult<QuotaDto>> GetQuotaAsync() => api.GetAsync<QuotaDto>("api/me/ai-quota");

    public Task<ApiResult<ScreeningJobDto>> StartScreeningAsync(Guid jobId)
        => api.PostAsync<ScreeningJobDto>("api/screening-jobs", new StartScreeningRequest(jobId));

    public Task<ApiResult<ScreeningJobDto>> GetScreeningJobAsync(Guid id)
        => api.GetAsync<ScreeningJobDto>($"api/screening-jobs/{id}");

    public Task<ApiResult<ScreeningJobDto>> GetLatestScreeningJobAsync(Guid jobId)
        => api.GetAsync<ScreeningJobDto>($"api/jobs/{jobId}/screening-jobs/latest");

    /// <summary>FR-19: nhat ky moi lan cham cua mot tin (chi HR chu tin, Admin).</summary>
    public Task<ApiResult<PagedResult<ScoringLogDto>>> GetScoringLogAsync(Guid jobId, int page, int pageSize)
        => api.GetAsync<PagedResult<ScoringLogDto>>(string.Create(
            CultureInfo.InvariantCulture, $"api/jobs/{jobId}/scoring-log?page={page}&pageSize={pageSize}"));

    public Task<ApiResult<AiScoreDto>> GetScoreAsync(Guid applicationId)
        => api.GetAsync<AiScoreDto>($"api/applications/{applicationId}/ai-score");

    public Task<ApiResult<List<InterviewQuestionDto>>> GenerateQuestionsAsync(Guid applicationId)
        => api.PostAsync<List<InterviewQuestionDto>>($"api/applications/{applicationId}/questions", null);

    public Task<ApiResult> SaveQuestionsAsync(Guid interviewId, IReadOnlyList<InterviewQuestionDto> questions)
        => api.PutAsync($"api/interviews/{interviewId}/questions", new SaveQuestionsRequest(questions));

    public Task<ApiResult<List<InterviewQuestionDto>>> GetQuestionsAsync(Guid interviewId)
        => api.GetAsync<List<InterviewQuestionDto>>($"api/interviews/{interviewId}/questions");
}

public sealed class ReportApi(ApiClient api)
{
    public Task<ApiResult<DashboardDto>> GetDashboardAsync() => api.GetAsync<DashboardDto>("api/reports/dashboard");

    public Task<ApiResult<PreviewOutcomeDto>> GetPreviewOutcomesAsync()
        => api.GetAsync<PreviewOutcomeDto>("api/reports/preview-outcomes");
}

public sealed class AdminApi(ApiClient api)
{
    public Task<ApiResult<List<UserDto>>> ListUsersAsync() => api.GetAsync<List<UserDto>>("api/admin/users");

    public Task<ApiResult> UpdateUserAsync(Guid id, UpdateUserRequest request)
        => api.PatchAsync($"api/admin/users/{id}", request);
}
