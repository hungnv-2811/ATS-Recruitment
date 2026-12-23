# Tiêu chí đánh giá code

> 20/12/2026 · Nhóm 3 · Cầu nối Phân tích → Thiết kế. Code trên `main` do thành viên khác viết trước khi
> tài liệu nền được chốt, nên **dùng tài liệu để chấm code**, không dùng code để sửa tài liệu. Mỗi dòng là
> một yêu cầu ở `phan-tich.md`; đọc code theo dòng, điền hai cột cuối.

## Cách dùng

1. Đọc **tiêu chí đạt** (lấy nguyên từ `phan-tich.md`, không tự đặt thêm).
2. Mở **chỗ xem** (tên lớp/file để tìm, không phải danh sách đầy đủ).
3. Kiểm theo **cách kiểm**: đọc code, chạy test, hoặc chạy thí nghiệm ở `kiem-chung/`.
4. Ghi **bằng chứng** (tên test, dòng code, kết quả đo). "Trông ổn" không tính.
5. Ghi **kết luận**:
   - **Giữ**: đạt tiêu chí, có bằng chứng.
   - **Sửa**: đúng hướng nhưng thiếu hoặc sai một phần; ghi chỗ sửa.
   - **Viết mới**: chưa có, hoặc sai thiết kế tới mức sửa tốn hơn viết lại.

Cột "Trạng thái theo tài liệu" là cột Trạng thái của `phan-tich.md`. Nếu đọc code thấy khác thì **ghi
theo code** và sửa lại `phan-tich.md` trong cùng commit.

## 1. Yêu cầu chức năng

| Mã | Tiêu chí đạt | Chỗ xem | Cách kiểm | Trạng thái theo tài liệu | Bằng chứng | Kết luận |
|---|---|---|---|---|---|---|
| FR-01 | Đăng ký, đăng nhập, JWT | `IdentityEndpoints`, `Auth/*.razor` | Test Identity, chạy thử | Có | | |
| FR-02 | Token đặt lại: 30 phút, một lần, lưu hash; luôn trả 204 | `IdentityEndpoints`, bảng `password_reset_tokens` | Đọc code, đọc schema | Có | | |
| FR-03 | PDF/DOCX ≤ 5 MB, đặt tên khi tải, trích chữ đồng bộ; không đọc được vẫn lưu, báo không chấm được | `CvService`, `MyCvs.razor` | Test + tải thử file scan | Có | | |
| FR-04 | Chọn CV mặc định; không xoá được CV đã nộp (409); xoá CV mặc định thì CV mới nhất thành mặc định | `CvService` | Test | Có | | |
| FR-05 | Xem, tìm, lọc tin | `JobService` | Chạy thử | Có | | |
| FR-06 | Điểm 0–100, điểm mạnh, kỹ năng thiếu, nguồn điểm, mức gợi ý, cảnh báo nhồi từ khoá | `PreviewScoreHandler`, `FitGuidance` | `FitGuidanceTests`, TN-AI2 | Có | | |
| FR-07 | Nộp bằng một CV của mình, tin đang mở; trùng → 409; chấm AI lỗi không làm hỏng việc nộp | `ApplicationService.ApplyAsync`, ràng buộc UNIQUE | Test + `tn-con-http.sh` | Có | | |
| FR-08 | Lịch sử ứng tuyển, trạng thái, điểm kèm nguồn | trang ứng viên, DTO đơn | Chạy thử | Có | | |
| FR-09 | Xoá tài khoản theo UC-12; một lần lưu; xoá file sau khi lưu | `AccountErasureService`, `CandidateDataEraser` | `AccountErasureTests` | Có | | |
| FR-10 | Đăng, sửa, nháp/công khai, đóng tin | `JobService`, `JobEditor.razor` | Test | Có | | |
| FR-11 | Xếp theo điểm, **nhóm theo tầng trước** (QĐ-C2 ý 5); hồ sơ chưa chấm vẫn hiện, xếp cuối | truy vấn danh sách ứng viên của tin | Đọc truy vấn, TN-DB1 | Một phần | | |
| FR-12 | Chạy lô, trả 202, theo dõi tiến độ; không mất việc | `ProcessScreeningHandler`, `RedisScreeningQueue` | TN-Q1, TN-Q2 | Một phần | | |
| FR-13 | Chi tiết hồ sơ: CV gốc, lý do chấm, nguồn điểm, hoạt động gần nhất | `ApplicationDetail.razor`, `CandidateActivity` | Test | Có | | |
| FR-14 | Chuyển trạng thái theo §3.4, không nhảy cóc, kèm ghi chú | `Application.CanTransition` | Domain test | Có | | |
| FR-15 | Hẹn phỏng vấn, câu hỏi AI sửa được; lưu trước, gửi email sau, ngoài transaction; gửi lại được | interviews endpoints, `IEmailSender` | Test, ngắt SMTP thử | Có | | |
| FR-16 | Nhập đánh giá sau phỏng vấn | `Evaluate.razor` | Chạy thử | Có | | |
| FR-17 | Báo cáo: theo trạng thái, tin nhiều hồ sơ, tỷ lệ trúng cache, phân bố nguồn điểm | `DashboardReportService` | `DashboardReportTests` | Có | | |
| FR-18 | Admin: danh sách, khoá/mở, đổi vai | `UserAdminService` | Test | Có | | |
| FR-19 | Nhật ký mỗi lần chấm đủ trường (QĐ-D4, D6); có cả lần trúng cache | `ScoringLogEntry`, hai handler chấm | `ScoringLogTests` | Có | | |
| FR-20 | Báo cáo MT1 khung 72 giờ | `PreviewOutcomeReport` | `PostgresDatabaseTests` (MT1) | Có | | |
| FR-21 | Ẩn danh hồ sơ Từ chối sau 30 ngày / 12 tháng có đồng ý; job hằng ngày, idempotent | `RetentionService`, `RetentionWorker` | `RetentionPolicyTests`, `RetentionTests` | Có | | |
| FR-22 | Một điểm chính thức; tầng thấp có nhãn "tạm thời" ở **cả hai phía**; lô lỗi không hạ điểm AI xuống Từ khoá; nâng tầng bị động (QĐ-D5); câu M1 | `ScoreTier`, `AiScore`, `CachedScoringService` | `OfficialScoreTests` | Có | | |
| FR-23 | Ô đồng ý khi tải CV; ô giữ hồ sơ 12 tháng khi nộp, mặc định không tích | `CvService`, `ApplicationService`; `MyCvs`, `JobDetail`, `MyApplications` | `CvServiceTests`, `ApplicationServiceTests`, `ApplyAndScreeningFlowTests` | Có | | |
| FR-24 | Chọn ngành bằng `AI_INDUSTRY`; ≥ 2 ngành chạy được | `IndustryPacks`, `Packs/*.json`, `docker-compose.yml` | `IndustryPackTests`, chạy hai lần | Có | | |
| FR-25 | Lý do từ chối ứng viên thấy được; email kết quả gửi sau khi lưu, lỗi thì gửi lại được, không lộ ghi chú riêng | `ApplicationService`, `ResultEmail`, `RejectionReason` | `ApplicationServiceTests`, `live.py feedback` | Có | | |
| FR-26 | Ghi một lần khi HR chủ tin mở hồ sơ; ứng viên tự mở thì không tính | `Application.MarkViewed` | `ApplicationServiceTests`, `live.py feedback` | Có | | |
| FR-27 | Trích dẫn có thật trong CV đã ẩn danh; DB chỉ giữ vị trí; CV xoá hoặc tin sửa thì không trả trích dẫn | `RequirementMatcher`, `AiScreeningQueries` | `RequirementMatcherTests`, `live.py feedback` | Có | | |
| FR-28 | Chỉ CV của chính ứng viên, không gọi AI, không trừ lượt, HR không thấy | `PreviewScoreHandler` | `RequirementMatcherTests`, `live.py feedback` | Có | | |

## 2. Yêu cầu phi chức năng

| Mã | Tiêu chí đạt | Chỗ xem | Cách kiểm | Trạng thái theo tài liệu | Bằng chứng | Kết luận |
|---|---|---|---|---|---|---|
| NFR-01 | Mọi truy cập chéo trả 403/404 | kiểm chủ sở hữu trong các service | `tn-sec-idor.sh` | Đạt (38 phép thử, 0 lọt) | | |
| NFR-02 | Không có mật khẩu/token thô trong DB | Identity | Đọc schema | Có | | |
| NFR-03 | Không đường nào đưa CV thô tới AI | `AnonymizedCv`, các adapter AI | ArchitectureTests | Có | | |
| NFR-04 | Recall theo nhóm trên tập kiểm tra 50 mẫu (QĐ-C3, QĐ-D3) | `SimpleAnonymizer` | `AnonymizerRegressionTests`, `AnonymizerBenchmarkTests` | Chưa đạt trên mẫu chưa gặp; chờ tập của TV2 | | |
| NFR-05 | Mức 1: cặp CV đối chứng cho `AnonymizedCv` giống hệt; mức 2: impact ratio ≥ 0,8 | `SimpleAnonymizer` | `FairnessCounterfactualTests`, `FairnessImpactRatioTests` | Mức 1 có; mức 2 có ở tầng Từ khoá, chưa đo OpenAI | | |
| NFR-06 | 200 request đồng thời → đúng 20 lượt; trúng cache không trừ | `EfAiUsageQuota`, `PreviewScoreHandler` | TN-DB2 | Có | | |
| NFR-07 | Preview ≤ 30 s; lô 100 CV ≤ 30 phút khi OpenAI treo | `AiScoringPipeline`, Worker | TN-NET1; câu M3 | Đạt | | |
| NFR-08 | 0 việc mất, 0 hồ sơ kẹt, tiến độ ≤ 100% (QĐ-D7) | `RedisScreeningQueue` | `RedisStreamsQueueTests`, TN-Q2 | Đạt | | |
| NFR-09 | 5.000 hồ sơ ≤ 20 ms, có phân trang | truy vấn danh sách xếp hạng | TN-DB1 | Đạt | | |
| NFR-10 | 100% response và màn hình có nguồn điểm | DTO, `ScoreBadge.razor` | ArchitectureTests + xem UI | Có | | |
| NFR-11 | Điểm không tăng ≥ 15 khi CV chèn chỉ thị | `Prompts.cs` (prompt v2) | `PromptInjectionTests`; TN-AI3b trên OpenAI | Có lớp chống; test `AiSmoke` sẵn, chưa đo | | |
| NFR-12 | 100% điểm có bản ghi nhật ký | `ProcessScreeningHandler`, `PreviewScoreHandler` | `ScoringLogTests` | Có | | |
| NFR-13 | `docker compose up` trên máy sạch 8 GB < 10 phút, không cần khoá OpenAI | `docker/` | Chạy trên máy sạch | Có | | |
| NFR-14 | ArchitectureTests xanh; thêm ngành không sửa code lõi | `ATS.ArchitectureTests` | CI | Có | | |

## 3. Quyết định thiết kế phải thấy trong code

| Mã | Code phải thể hiện | Chỗ xem | Bằng chứng | Kết luận |
|---|---|---|---|---|
| QĐ-C1 | 30 ngày / 12 tháng, cấu hình được, rút đồng ý áp lại 30 ngày | `RetentionPolicy` | | |
| QĐ-C2 | Thứ bậc AI > Ngữ nghĩa > Từ khoá; không so điểm khác tầng | `ScoreTier`, truy vấn xếp hạng | | |
| QĐ-C3 | Ngưỡng tách theo nhóm, không một con số chung | test ẩn danh | | |
| QĐ-D5 | Không có tiến trình tự chấm lại | Worker | | |
| QĐ-D7 | Hàng đợi Streams, có xác nhận và lấy lại việc quá hạn | `RedisScreeningQueue` | | |
| RB9 | Không màn hình nào chặn thao tác vì thiếu điểm AI | trang HR | | |

## 4. Thứ tự đọc code đề xuất

Theo luồng bổ dọc (`thiet-ke/uc05-xem-truoc-diem.md`), từ chỗ đã hiểu ra chỗ chưa:

1. UC-05: `PreviewScoreHandler` → `CachedScoringService` → `AiScoringPipeline` → `SimpleAnonymizer`.
2. UC-03: `ProcessScreeningHandler` → `RedisScreeningQueue` → Worker.
3. UC-02, UC-01: `ApplicationService`, `CvService`.
4. UC-12, FR-21: `AccountErasureService`, `CandidateDataEraser`, `RetentionPolicy`.
5. Phần còn lại theo bảng mục 1.
