using System.Net;
using ATS.Recruitment.Domain;
using ATS.SharedKernel.Ports;

namespace ATS.Recruitment.Application.Services;

/// <summary>Noi dung email bao ket qua ung tuyen.</summary>
internal static class ResultEmail
{
    public static EmailMessage Build(string to, string candidateName, string jobTitle, ApplicationStatus status, RejectionReason? reason)
    {
        if (status is not (ApplicationStatus.Hired or ApplicationStatus.Rejected))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Chi bao ket qua khi don da ket thuc.");
        }

        string[] lines = status == ApplicationStatus.Hired
            ?
            [
                $"Chúc mừng bạn đã được nhận vào vị trí {jobTitle}.",
                "Nhà tuyển dụng sẽ liên hệ với bạn về các bước tiếp theo.",
            ]
            :
            [
                $"Cảm ơn bạn đã ứng tuyển vị trí {jobTitle}. Lần này nhà tuyển dụng chưa chọn hồ sơ của bạn.",
                .. ReasonText(reason) is { } text ? new[] { $"Lý do: {text}." } : [],
                "Kết quả này chỉ áp dụng cho vị trí trên. Bạn vẫn có thể ứng tuyển các tin khác.",
            ];

        var html = $"<p>Chào {WebUtility.HtmlEncode(candidateName)},</p>"
                   + string.Concat(lines.Select(l => $"<p>{WebUtility.HtmlEncode(l)}</p>"));
        return new EmailMessage(to, $"Kết quả ứng tuyển: {jobTitle}", html, $"Chào {candidateName},\n\n{string.Join("\n\n", lines)}");
    }

    private static string? ReasonText(RejectionReason? reason) => reason switch
    {
        RejectionReason.MissingSkills => "kỹ năng chưa khớp với yêu cầu của vị trí",
        RejectionReason.InsufficientExperience => "kinh nghiệm chưa đủ so với yêu cầu của vị trí",
        RejectionReason.PositionFilled => "vị trí đã tuyển đủ người",
        RejectionReason.LocationOrSchedule => "địa điểm hoặc thời gian làm việc chưa phù hợp",
        _ => null,
    };
}
