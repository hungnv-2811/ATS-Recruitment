# Rà soát: mục tiêu ↔ code — giữ hay sửa

> **SUPERSEDED (20/12/2026)** — bốn câu hỏi Q1–Q4 ở mục 4 đã được chốt ở `khao-sat.md` §2.2
> (Q1=a cả hai phía, Q2=a theo hệ thống, Q3=a nhật ký xem trước điểm) và `phan-tich.md` §3.9,
> §3.10. File này giữ lại để tra lịch sử rà soát mã **S1–S9** (các chỗ code đang nợ); phần
> "4 quyết định nhóm phải chốt" không còn mở.
>
> Bản 1 · 19/12/2026 · Nhóm 3. Đối chiếu `docs/project-brief.md` (mục tiêu, OKR, USP), `docs/use-cases.md`
> với code trên nhánh `main` và kết quả `docs/kiem-chung/`. Mỗi dòng phải có bằng chứng; "trông ổn" không tính.

## 1. Mục tiêu chính (đề xuất giữ, chờ nhóm chốt 4 quyết định ở mục 4)

SmartATS giúp **ứng viên biết CV thiếu gì so với JD trước khi nộp** và giúp **HR xếp hạng một lô CV có giải thích**,
mà **không gửi dữ liệu cá nhân thô cho AI**. Luồng phải chạy được khi bảo vệ:

```
Ứng viên tải CV → xem trước điểm (có nhãn nguồn + điểm thiếu) → nộp
→ HR chạy sàng lọc lô → danh sách xếp hạng → hẹn phỏng vấn + câu hỏi AI → đánh giá → chuyển trạng thái
```

Mục tiêu đo được giữ nguyên 4 OKR của brief, nhưng **OKR 1 và OKR 4 hiện chưa đo/chưa đạt được** (mục 3).

## 2. Chức năng: đã có, có bằng chứng → Giữ

| Yêu cầu | Code | Bằng chứng | Quyết định |
|---|---|---|---|
| Đăng ký / đăng nhập / quên mật khẩu (UC-06) | `IdentityEndpoints`, `Auth/*.razor` | test Identity + IntegrationTests | Giữ |
| Nhiều CV, đặt mặc định, xoá (UC-01) | `cvs.*` endpoints, `MyCvs.razor` | `CvService` tests | Giữ |
| Đăng / sửa / mở / đóng tin | `jobs.*` endpoints, `JobEditor.razor` | `JobService` tests | Giữ |
| Ứng tuyển chọn 1 CV (UC-02), chống nộp trùng | `ApplyAsync`, unique `(job_id, candidate_id)` → 409 | test + ràng buộc DB | Giữ (xác nhận bằng `tn-con-http.sh` b) |
| Xem trước điểm, hạn mức 20/ngày (UC-05) | `PreviewScoreHandler`, `EfAiUsageQuota` | TN-DB2: 200 request đồng thời → đúng 20 | Giữ |
| Nhãn nguồn điểm + lý do (OKR 3, USP 2) | `AdapterUsed`, `strengths/gaps` | ArchitectureTests ép port | Giữ |
| PII compile-time (USP 1, ADR-3) | `AnonymizedCv` ctor `internal` | ArchitectureTests | Giữ **đường đi**; chất lượng lọc → mục 3 |
| Fallback 3 tầng (USP 3) | `AiScoringPipeline` | TN-NET1: rơi về Keyword đúng | Giữ cho preview; lô → mục 3 |
| State machine trạng thái ứng tuyển | `Application.CanTransition` | Domain tests | Giữ |
| Phỏng vấn + câu hỏi AI + đánh giá (UC-04) | `interviews.*`, `Evaluate.razor` | tests | Giữ |
| Xoá tài khoản (UC-12, NĐ 356/2025) | `AccountErasureService` | 13 test (Phần 3) | Giữ |
| Dashboard báo cáo | `DashboardReportService` | `DashboardReportTests` | Giữ |
| Phân quyền theo chủ sở hữu (IDOR) | kiểm tra owner trong service | chưa chạy `tn-sec-idor.sh` | Giữ tạm, **chạy kiểm chứng trong tuần** |

## 3. Có bằng chứng sai hoặc thiếu → Sửa

| # | Vấn đề | Bằng chứng | Mức | Hướng sửa |
|---|---|---|---|---|
| S1 | Worker chết giữa chừng làm **mất việc**, đơn kẹt `Processing`, lô kẹt `Running` | TN-Q1 (mất 1/30), đọc `RedisScreeningQueue` (`RPOP`) | **P1** | `LMOVE` + ACK + khôi phục khi khởi động; đếm tiến độ idempotent. **Đã sửa** (Redis Streams, QĐ-D7) |
| S2 | Bộ ẩn danh lọt CCCD, tuổi, giới tính, email `[at]`, tên trong câu | TN-AI1: chặn 1/12 dạng tự nhiên | **P1** | Thêm regex; 21 mẫu thành test hồi quy có ngưỡng. **Đã sửa một phần**, xem NFR-04 |
| S3 | Prompt injection: CV giả được mốc `--- JD ---` | TN-AI3 | P2 | Bọc `<cv>`, lọc mốc, câu dặn trong prompt |
| S4 | Danh sách xếp hạng kéo toàn văn CV để lấy tên | TN-DB1: 86 ms/39 MB vs 5 ms ở 5k hồ sơ | P2 | Projection `GetNamesByIdsAsync`. **Đã sửa** |
| S5 | OpenAI treo → lô 100 CV ≈ 50 phút (phá OKR 2 "< 30 phút") | TN-NET1 | P2 | Circuit breaker trong worker. **Đã sửa** (`CircuitBreaker`) |
| S6 | Nhồi 1 dòng kỹ năng: điểm 67 → 100, không cảnh báo | TN-AI2 | P3 | Tín hiệu "kỹ năng không có ngữ cảnh" |
| S7 | **OKR 1 không đo được**: không có log nào nối "preview tin X" với "có nộp tin X không" | đọc schema: `ai_usage_quotas` chỉ đếm theo ngày | P2 | Bảng `preview_events(user, job, score, at)` hoặc đổi OKR (quyết định Q3). **Đã sửa** (FR-19, FR-20) |
| S8 | **OKR 4 chưa đạt được**: Industry Pack chọn theo cả hệ thống (`Ai:Industry`), không theo tin | `AiScreeningModule.cs:65` | P2 | Tuỳ quyết định Q2 |
| S9 | CODEOWNERS dùng username giả → GitHub bỏ qua cả file | `.github/CODEOWNERS` | P3 | Điền username thật. **Đã sửa** cho cả 3 thành viên |

## 4. Bốn quyết định nhóm phải chốt (chưa chốt thì chưa sửa S7, S8)

| # | Câu hỏi | Lựa chọn | Đề xuất |
|---|---|---|---|
| Q1 | Người dùng chính khi bảo vệ? | (a) cả hai phía như brief · (b) chỉ ứng viên · (c) chỉ HR | (a): code đã có đủ hai phía, đổi bây giờ tốn hơn giữ |
| Q2 | Industry Pack chọn ở đâu? | (a) theo hệ thống (như hiện tại), demo ngành 2 bằng cách đổi cấu hình · (b) theo từng tin, cần migration `jobs.industry` | (a) nếu gấp: đạt OKR 4 bằng 2 lần chạy demo; ghi (b) vào hướng phát triển |
| Q3 | OKR 1 đo thế nào? | (a) thêm bảng log preview · (b) đổi KPI thành khảo sát người dùng thử | (a): ~1 ngày, cho số thật khi bảo vệ |
| Q4 | Thứ tự sửa? | S1, S2 trước (P1), rồi S7/S8 theo Q2–Q3, rồi P2 còn lại | Như cột Mức |

## 5. Không thuộc phạm vi đã có nhưng use-cases.md vẫn ghi → sửa tài liệu, không viết code

| Mục trong use-cases.md | Thực tế | Quyết định |
|---|---|---|
| "Cập nhật hồ sơ cá nhân" (ứng viên) | Không có endpoint `PUT /api/me` | Bỏ khỏi phạm vi, ghi hướng phát triển |
| "Đặt tên / mô tả CV" sau khi tải lên | Đặt tên lúc tải lên; không sửa được sau | Ghi đúng như code |
| "Ghi chú riêng" của HR | Chỉ ghi kèm khi đổi trạng thái (`ChangeStatusRequest.Note`) | Ghi đúng như code |
| Admin "Xem log hệ thống" | Không có | Bỏ khỏi phạm vi |
