# Phân công công việc — Nhóm 3 (3 thành viên)

Dự án 4 tháng: 22/08/2026 → 31/01/2027. Đóng băng code khoảng 22/01/2027.

| Thành viên | Tháng 1 (22/08 – 21/09) | Tháng 2 (22/09 – 15/11) | Tháng 3 (16/11 – 23/12) | Tháng 4 (24/12 – 31/01) |
|---|---|---|---|---|
| **Hoạt** (nhóm trưởng) | Lập nhóm, chọn đề tài ATS có AI sàng lọc CV; viết README, mô tả dự án; chốt kiến trúc hai đối tượng Ứng viên và HR | Theo dõi tiến độ, họp nhóm hằng tuần; gom yêu cầu cho use case và contract API | Khảo sát lại (đối thủ, người dùng, pháp lý NĐ 356/2025); phân tích yêu cầu FR/NFR, quyết định QĐ-C1..C3, QĐ-D1..D8; rà code theo tài liệu; vá lỗ hổng gói NuGet; chuẩn bị demo 3 vai | FR-23: bắt buộc đồng ý khi tải CV, lưu thời điểm đồng ý; FR-21: ẩn danh hồ sơ bị từ chối quá hạn; FR-19/FR-20: nhật ký chấm điểm và báo cáo; gộp tài liệu, báo cáo, slide |
| **Hùng** | Khởi tạo repo; chương kiến trúc (3 ADR); Docker PostgreSQL + Redis; khung solution 18 project, 5 quy tắc kiến trúc; CI, .NET 10 | Viết contract API; code module Identity, Recruitment, AiScreening, Worker và giao diện Blazor | Gộp code vào `main`; migration 14 bảng, dữ liệu demo; test Postgres thật, test end-to-end; làm lại giao diện | QĐ-C2: danh sách HR xếp theo tầng chấm trước, điểm sau; FR-22: điểm chính thức; NFR-04: tập 200 CV mẫu đo độ chính xác; NFR-05, NFR-11; báo cáo phần AI |
| **[Tên bạn thứ 3]** | Cài môi trường (.NET 10, Docker); tìm hiểu các ATS có sẵn cho phần khảo sát | Chuẩn bị CV và JD mẫu để thử chấm điểm; test tay đăng nhập, nộp đơn | Test tay theo kịch bản demo; tìm hiểu Worker và hàng đợi | NFR-08: Worker khởi động lại tự gỡ hồ sơ kẹt; hàng đợi Redis Streams; NFR-09 phân trang, NFR-07 lô 100 CV; NFR-01 kiểm tra quyền truy cập; báo cáo phần kiến trúc, kiểm thử |

Chi tiết việc còn nợ và thứ tự làm: `phan-tich.md` §3.11.
