using System.Globalization;

namespace ATS.Web.Services;

/// <summary>Chuoi hien thi tieng Viet cho cac gia tri enum ma API tra ve.</summary>
public static class Labels
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Thu tu chuoi trang thai nghiep vu (architecture.md muc 4.1), Rejected tach rieng.</summary>
    public static readonly string[] ApplicationFlow = ["Applied", "Screening", "Interview", "Hired"];

    public static readonly string[] EmploymentTypes = ["FullTime", "PartTime", "Internship", "Contract"];

    public static string ApplicationStatus(string? status) => status switch
    {
        "Applied" => "Đã nộp",
        "Screening" => "Sàng lọc",
        "Interview" => "Phỏng vấn",
        "Hired" => "Nhận",
        "Rejected" => "Từ chối",
        _ => status ?? "—",
    };

    /// <summary>Ly do tu choi, theo thu tu hien trong o chon cua HR.</summary>
    public static readonly string[] RejectionReasons =
        ["MissingSkills", "InsufficientExperience", "PositionFilled", "LocationOrSchedule", "Other"];

    public static string RejectionReason(string? reason) => reason switch
    {
        "MissingSkills" => "Kỹ năng chưa khớp với yêu cầu",
        "InsufficientExperience" => "Kinh nghiệm chưa đủ",
        "PositionFilled" => "Vị trí đã tuyển đủ người",
        "LocationOrSchedule" => "Địa điểm hoặc thời gian chưa phù hợp",
        _ => "Không nêu lý do cụ thể",
    };

    public static string RequirementStatus(string? status) => status switch
    {
        "Met" => "Có trong CV",
        "Unclear" => "Chưa rõ",
        _ => "Chưa thấy trong CV",
    };

    public static string JobStatus(string? status) => status switch
    {
        "Draft" => "Nháp",
        "Open" => "Đang mở",
        "Closed" => "Đã đóng",
        "Expired" => "Hết hạn", // chi de hien thi: API van tra Status = Open + IsExpired
        _ => status ?? "—",
    };

    public static string EmploymentType(string? type) => type switch
    {
        "FullTime" => "Toàn thời gian",
        "PartTime" => "Bán thời gian",
        "Internship" => "Thực tập",
        "Contract" => "Hợp đồng",
        _ => type ?? "—",
    };

    public static string ScreeningStatus(string? status) => status switch
    {
        "Processing" => "đang chấm",
        "Scored" => "đã chấm",
        "Failed" => "không chấm được",
        _ => "chưa chấm",
    };

    public static string InterviewMode(string? mode) => mode switch
    {
        "online" => "Online",
        "onsite" => "Tại văn phòng",
        _ => mode ?? "—",
    };

    public static string InterviewStatus(string? status) => status switch
    {
        "Scheduled" => "Đã hẹn",
        "Done" => "Đã phỏng vấn",
        "Cancelled" => "Đã huỷ",
        _ => status ?? "—",
    };

    public static string Recommendation(string? value) => value switch
    {
        "Hire" => "Nhận",
        "Consider" => "Cân nhắc",
        "Reject" => "Từ chối",
        _ => value ?? "—",
    };

    public static string QuestionCategory(string? category) => category?.ToLowerInvariant() switch
    {
        "technical" => "Chuyên môn",
        "behavioral" => "Hành vi",
        "situational" => "Tình huống",
        _ => category ?? "Khác",
    };

    public static string ScoringKind(string? kind) => kind switch
    {
        "Preview" => "Ứng viên xem trước",
        "Batch" => "Sàng lọc lô",
        "AutoOnApply" => "Tự chấm khi nộp",
        _ => kind ?? "—",
    };

    /// <summary>
    /// Tach yeu cau dang "Kỹ năng bắt buộc: C#, .NET. Ưu tiên: Git." thanh tung nhom co tieu de. Van tu do
    /// (khong phai danh sach) tra ve rong de man hinh hien nguyen van.
    /// </summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<string> Skills)> RequirementGroups(string? requirements)
    {
        var groups = new List<(string, IReadOnlyList<string>)>();
        foreach (var part in (requirements ?? string.Empty).Split([". ", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = part.IndexOf(':', StringComparison.Ordinal);
            var skills = part[(colon + 1)..].TrimEnd('.')
                .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (skills.Any(s => s.Length > 40))
            {
                return [];
            }

            groups.Add((colon < 0 ? string.Empty : part[..colon].Trim(), skills));
        }

        return groups;
    }

    /// <summary>Vai ky nang dau tien cua tin, cho the viec lam o man danh sach.</summary>
    public static IReadOnlyList<string> SkillChips(string? requirements, int max)
        => RequirementGroups(requirements).SelectMany(g => g.Skills).Take(max).ToList();

    /// <summary>"Nguyen Van An" → "NA": chu dau cua ho va ten.</summary>
    public static string Initials(string? name)
    {
        var parts = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant(),
        };
    }

    public static string Role(string? role) => role switch
    {
        Roles.Candidate => "Ứng viên",
        Roles.Hr => "Nhà tuyển dụng",
        Roles.Admin => "Quản trị viên",
        _ => role ?? "—",
    };

    /// <summary>Anh tin Open qua proxy cua Web (Program.cs); <paramref name="version"/> doi khi thay anh.</summary>
    public static string JobImageUrl(Guid jobId, string version) => $"job-images/{jobId}?v={version}";

    public static string Date(DateOnly value) => value.ToString("dd/MM/yyyy", Vi);

    public static string Date(DateTimeOffset? value)
        => value is null ? "—" : value.Value.ToLocalTime().ToString("dd/MM/yyyy", Vi);

    public static string DateTime(DateTimeOffset? value)
        => value is null ? "—" : value.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", Vi);

    public static string Percent(double ratio) => ratio.ToString("P0", Vi);

    /// <summary>Cac trang thai HR co the chuyen toi tu trang thai hien tai — khop luat o contracts.md 8.3.</summary>
    public static IReadOnlyList<string> NextStatuses(string? current) => current switch
    {
        "Applied" => ["Screening", "Rejected"],
        "Screening" => ["Interview", "Rejected"],
        "Interview" => ["Hired", "Rejected"],
        _ => [],
    };
}
