namespace ATS.Web.Models;

// Loi van dong y (FR-23). Doi loi van thi doi phien ban O DAY va o ATS.Recruitment.Domain.ConsentNotice:
// may chu chi nhan dung phien ban hien hanh, nen quen doi mot ben thi khong tai duoc CV (lo ra ngay).
public static class ConsentText
{
    public const string CvProcessingVersion = "cv-2026-12";

    public const string CvProcessing =
        "Tôi đồng ý cho SmartATS lưu và xử lý dữ liệu cá nhân trong CV này để phục vụ ứng tuyển. "
        + "CV được ẩn danh trước khi AI chấm; điểm chỉ là gợi ý, quyết định do nhà tuyển dụng đưa ra.";

    public const string KeepProfile =
        "Cho phép giữ hồ sơ của đơn này 12 tháng nếu bị từ chối, để được xét cho tin khác (không bắt buộc; "
        + "không chọn thì thời hạn là 30 ngày). Bạn rút lại được ở \"Hồ sơ đã nộp\".";
}
