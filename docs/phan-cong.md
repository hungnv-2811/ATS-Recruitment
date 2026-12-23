# Phân công công việc: Nhóm 3 (3 thành viên)

> Bảng lập ngày 23/12/2026. Các tuần trước ngày này là phân bổ người phụ trách theo kế hoạch, không phải nhật ký làm việc. Ngày làm và người viết code xem lịch sử commit trên GitHub.

## Theo tuần

| Tuần | Thời gian | Mốc | Hoạt | Tuấn Anh | Hùng |
|---|---|---|---|---|---|
| 1 | 21/09 – 27/09 | Tài khoản và đăng nhập | Gửi email qua SMTP/MailHog, cấu hình JWT, bảng tài khoản | Đăng ký, đăng nhập, quên mật khẩu (nghiệp vụ và API) | Màn đăng nhập, đăng ký, quên mật khẩu |
| 2 | 28/09 – 04/10 | Tin tuyển dụng và nhiều CV | Lưu file CV, trích văn bản từ PDF và DOCX | Nghiệp vụ và API cho tin tuyển dụng, CV | Màn CV của tôi, danh sách tin, quản lý tin |
| 3 | 05/10 – 11/10 | Ứng tuyển và ẩn danh | Khung Worker, bảng dữ liệu của phần AI | Nộp đơn, luật chuyển trạng thái | Màn ứng tuyển, lịch sử nộp; tách kỹ năng từ tin |
| 4 | 12/10 – 18/10 | AI giả lập chạy trọn luồng | Hàng đợi Redis, bộ nhớ đệm điểm, hạn mức lượt chấm | Ẩn danh CV và test; danh sách xếp hạng cho HR | Màn xếp hạng, tiến độ sàng lọc, chi tiết hồ sơ |
| 5 | 19/10 – 25/10 | AI chấm điểm thật | Chấm theo từ khoá, cấu hình AI chung cho API và Worker | API xem trước điểm và sàng lọc cả lô, kèm test | Kết nối OpenAI, chuỗi dự phòng; màn xem độ phù hợp |
| 6 | 26/10 – 01/11 | Phỏng vấn | AI gợi ý câu hỏi phỏng vấn; CI kiểm tra định dạng code | Hẹn phỏng vấn, đánh giá, email mời | Màn hẹn phỏng vấn, câu hỏi, đánh giá |
| 7 | 02/11 – 08/11 | Báo cáo và phân quyền | Số liệu báo cáo (SQL); chấm theo ngữ nghĩa | Quản trị tài khoản; quy tắc kiến trúc tự kiểm | Chặn trang theo vai, màn báo cáo, làm lại giao diện |
| 8 | 09/11 – 15/11 | Tích hợp | Migration, dữ liệu demo, kiểm trên PostgreSQL thật | Test API và test trọn luồng, phân quyền chéo | Ghép các nhánh, thu hồi phiên đăng nhập, test PostgreSQL |
| 9 | 16/11 – 22/11 | Ổn định bản demo | Biến môi trường và cấu hình Docker | Cập nhật tài liệu API theo code | Chỉnh giao diện, cấu hình demo qua mạng |
| 10 | 23/11 – 29/11 | Rà soát | Rà soát kiến trúc, hàng đợi, hiệu năng | Rà soát nghiệp vụ, phân quyền, dữ liệu cá nhân | Rà soát giao diện, nhãn nguồn điểm |
| 11 | 30/11 – 06/12 | Khảo sát bổ sung | Khảo sát sản phẩm tương tự và công nghệ | Khảo sát pháp lý, soạn phiếu HR | Phân tích người dùng, soạn phiếu ứng viên |
| 12 | 07/12 – 13/12 | Chức năng sau khảo sát | Đổi ngành nghề bằng cấu hình (Industry Pack) | Xoá tài khoản và dữ liệu cá nhân (UC-12) | Hướng dẫn đọc điểm, hoạt động gần nhất của ứng viên |
| 13 | 14/12 – 20/12 | Phân tích và kiểm chứng | Yêu cầu FR/NFR, quyết định thiết kế, kế hoạch ưu tiên | Chống chèn lệnh vào prompt; thí nghiệm kiểm chứng | Bộ tài liệu UC-05, tiêu chí đánh giá code |
| 14 | 21/12 – 27/12 | Hoàn thiện | Khảo sát đối thủ chi tiết, thiết kế nền, gộp tài liệu; review PR của Tuấn Anh *(chờ PR)* | Lý do từ chối và email, mốc đã xem, bảng từng yêu cầu, gợi ý CV khác (FR-25 đến FR-28) *(chờ PR)* | 13 mục ưu tiên, giao diện mới, chạy thử trên hệ thống thật |
| 15 | 28/12 – 03/01 | Đo đạc và báo cáo | Đo chống chèn lệnh và công bằng trên OpenAI thật (NFR-11, NFR-05) *(chưa làm)* | Tự soạn 50 mẫu CV để đo ẩn danh (NFR-04) *(chưa làm)* | Thu phiếu khảo sát người dùng, hoàn thiện báo cáo *(chưa làm)* |

Việc không ghi chú là đã có trong `main`.

## Tổng hợp

| Thành viên | Vai chính | Số việc | Khối lượng |
|---|---|---|---|
| Hoạt | Dữ liệu, hạ tầng, Worker | 15 | 33 |
| Tuấn Anh | Nghiệp vụ, API | 15 | 33 |
| Hùng | Giao diện | 15 | 33 |

Phần AI và kiểm thử chia đều cho cả ba. Khối lượng là ước lượng khi chia việc (1 = nhỏ, 2 = vừa, 3 = lớn), không phải số giờ đã làm.
