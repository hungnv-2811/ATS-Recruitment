# Use case

> TV2 phụ trách tài liệu này. Cập nhật 19/12/2026 theo `khao-sat.md` (bản chốt) và `phan-tich.md`:
> mỗi use case ghi mã yêu cầu FR/NFR nó thực hiện; thêm UC-13; bỏ ba mục ngoài phạm vi (`phan-tich.md` 3.2e).

## 1. Tác nhân

| Tác nhân | Vai | Mô tả |
|---|---|---|
| **Ứng viên** | Chủ thể nghiệp vụ | Người bên ngoài, đăng ký tài khoản, quản lý nhiều CV, tự ứng tuyển vào tin |
| **HR** | Chủ thể nghiệp vụ | Người của tổ chức tuyển dụng: đăng tin, quản lý ứng viên, sàng lọc, phỏng vấn |
| Quản trị viên | Vai kỹ thuật | Quản lý tài khoản, phân quyền — không tham gia nghiệp vụ tuyển dụng |
| Dịch vụ AI, máy chủ email | Hệ thống ngoài | AI chỉ nhận `AnonymizedCv`; email gửi đặt lại mật khẩu, lời mời phỏng vấn |
| Bộ hẹn giờ (Worker) | Hệ thống trong | Chạy UC-13 hằng ngày |

## 2. Use case chính

### 2.1. Ứng viên

```
Ứng viên
  ├── Đăng ký / đăng nhập
  ├── Quên mật khẩu → nhận email đặt lại (token hết hạn 30 phút, dùng 1 lần)
  ├── Quản lý CV (nhiều CV cùng lúc)
  │     ├── Upload CV mới (PDF/DOCX), đặt tên lúc tải, đồng ý xử lý dữ liệu (FR-23, mới)
  │     ├── Chọn CV mặc định
  │     └── Xóa CV
  ├── Xem danh sách tin tuyển dụng
  │     └── Tìm kiếm, lọc theo vị trí / kỹ năng
  ├── Xem chi tiết tin
  ├── ⭐ Ứng tuyển: chọn 1 trong các CV → nộp
  │     └── AI chấm % phù hợp trước khi nộp (xem để cân nhắc) — UC-05
  ├── Xem lịch sử ứng tuyển
  │     └── Xem trạng thái, ngày HR đã xem hồ sơ, lý do nếu bị từ chối (UC-14)
  ├── Xem điểm phù hợp & tóm tắt của mình
  └── Xoá tài khoản và dữ liệu cá nhân (UC-12, NĐ 356/2025)
```

### 2.2. HR

```
HR
  ├── Đăng nhập / quên mật khẩu
  ├── Đăng / sửa / đóng tin tuyển dụng
  ├── Xem danh sách ứng viên đã nộp vào tin mình quản lý
  │     └── Xem điểm AI (nếu đã chấm) — xếp hạng theo điểm
  ├──  Khởi chạy sàng lọc AI cho tin (nền, hàng loạt)
  ├── Theo dõi tiến độ sàng lọc (đã xong 180/300)
  ├── Xem chi tiết hồ sơ ứng viên
  │     ├── Xem CV (bản gốc)
  │     ├── Xem tóm tắt AI + điểm phù hợp + lý do
  │     └── (ghi chú nhập kèm khi chuyển trạng thái)
  ├── Chuyển trạng thái ứng tuyển (theo state machine)
  │     └── Nhận / Từ chối: chọn lý do, gửi email báo kết quả (UC-14)
  ├── Xếp lịch phỏng vấn
  │     └──  AI sinh bộ câu hỏi phỏng vấn từ JD + CV
  ├── Nhập đánh giá sau phỏng vấn
  └── Xem báo cáo & thống kê
```

### 2.3. Quản trị viên

```
Quản trị viên
  ├── Quản lý tài khoản (khóa/mở, đặt lại mật khẩu)
  └── Xem báo cáo toàn hệ thống
```

### 2.4. Hệ thống

```
Bộ hẹn giờ (Worker)
  ├── Xoá / ẩn danh hồ sơ bị Từ chối quá thời hạn lưu trữ (UC-13, mới)
  └── Ghi nhật ký mỗi lần chấm điểm (FR-19, mới — chạy trong UC-03, UC-05)
```

## 3. Sơ đồ use case (mermaid)

```mermaid
graph LR
    Candidate[Ứng viên]
    HR[HR]
    Admin[Quản trị viên]

    Candidate --> UC1[Quản lý CV]
    Candidate --> UC2[Xem tin & ứng tuyển]
    Candidate --> UC3[Xem trạng thái hồ sơ]

    HR --> UC4[Đăng tin]
    HR --> UC5[Sàng lọc AI]
    HR --> UC6[Xếp phỏng vấn + AI gợi ý câu hỏi]
    HR --> UC7[Chuyển trạng thái]
    HR --> UC8[Xem báo cáo]

    Admin --> UC9[Quản lý tài khoản]

    Candidate --> UC12[UC-12 Xoá tài khoản]
    Timer[Bộ hẹn giờ] --> UC13[UC-13 Xoá hồ sơ hết hạn]

    UC2 -.gọi.-> UC10[AI chấm phù hợp]
    UC5 -.gọi.-> UC10
    UC6 -.gọi.-> UC11[AI sinh câu hỏi]
```

## 4. Trạng thái ứng tuyển (state machine)

```
Đã nộp → Sàng lọc → Phỏng vấn → Nhận
              ↘             ↘
                Từ chối       Từ chối
```

**Quy tắc:**
- Chỉ HR được chuyển trạng thái, ứng viên chỉ xem
- Không được nhảy cóc từ "Đã nộp" thẳng sang "Nhận"
- Trạng thái không tự động chuyển theo điểm AI (RB9)
- **Mới:** hồ sơ Từ chối quá thời hạn lưu trữ được ẩn danh (UC-13); trạng thái giữ nguyên "Từ chối"

## 5. Trạng thái sàng lọc AI — tách riêng khỏi trạng thái ứng tuyển

```
Chưa chấm → Đang chấm → Đã chấm
                    ↘
                      Không chấm được  (LLM lỗi / PDF hỏng / hết fallback)

Đang chấm → Chưa chấm   (mới: Worker chết hoặc tắt giữa chừng → việc được trả lại hàng đợi, NFR-08)
```

**Ràng buộc:** hai chuỗi trạng thái này **độc lập**. HR vẫn xem CV, vẫn chuyển trạng thái ứng
tuyển bình thường khi cột điểm AI còn trống hoặc `Không chấm được`. Không màn hình nào được
chặn thao tác vì thiếu điểm AI.

## 6. Đặc tả use case

### UC-01: Ứng viên upload CV

- **Yêu cầu** (`phan-tich.md`): FR-03, FR-04, FR-23

- **Tác nhân**: Ứng viên
- **Tiền điều kiện**: Đã đăng nhập
- **Luồng chính**:
  1. Ứng viên chọn "Thêm CV mới"
  2. Chọn file PDF hoặc DOCX (≤ 5 MB)
  3. Nhập tên CV (ví dụ "CV Backend Java 2026") và tích ô đồng ý xử lý dữ liệu (bắt buộc, không tích sẵn; FR-23)
  4. Hệ thống lưu file, tạo bản ghi `Cv`
  5. Hệ thống trích xuất text **đồng bộ ngay lúc upload** (file ≤ 5 MB nên nhanh) và lưu
     `cvs.extracted_text` — chốt ở `contracts.md` 8.2 (lệch so với bản đầu "trích nền": đồng bộ
     thì CV vừa upload đã dùng được để preview/nộp, không cần thêm hàng đợi)
  6. CV đầu tiên của ứng viên tự thành CV mặc định
- **Luồng phụ**:
  - File > 5 MB hoặc không phải PDF/DOCX, hoặc thiếu đồng ý → báo lỗi `400`
  - File không đọc được text → cho phép nhưng `HasText = false` (cột `extracted_text` rỗng), AI sẽ không chấm được
  - Xoá CV đã dùng để nộp đơn → `409`; xoá CV mặc định → CV mới nhất còn lại thành mặc định
- **Kết quả**: CV xuất hiện trong danh sách CV của ứng viên

### UC-02: Ứng viên ứng tuyển vào tin

- **Yêu cầu** (`phan-tich.md`): FR-07

- **Tác nhân**: Ứng viên
- **Tiền điều kiện**: Đã đăng nhập, có ít nhất 1 CV, tin đang mở
- **Luồng chính**:
  1. Ứng viên xem chi tiết tin
  2. Bấm "Ứng tuyển"
  3. Chọn 1 CV trong danh sách CV của mình (mặc định là CV default)
  4. Tuỳ chọn: tích "giữ hồ sơ 12 tháng" (không tích sẵn, rút lại được; FR-23)
  5. Xác nhận → hệ thống tạo bản ghi `Application(candidateId, jobId, cvId, status=Đã nộp)`
  6. Hệ thống enqueue sàng lọc AI cho `Application` này
  7. Trả về màn hình chờ; điểm phù hợp hiện lên khi AI xong (polling 3s)
- **Luồng phụ**:
  - Đã ứng tuyển tin này rồi → `409` (mỗi ứng viên một đơn/tin). *Lệch so với bản đầu "hỏi có
    muốn thay CV không": phase 1 chưa làm đổi CV của đơn đã nộp — đơn có thể đã được AI chấm
    theo CV cũ.*
  - Chưa có CV → chuyển sang màn upload CV trước
  - Yêu cầu chấm AI lỗi (Redis/AiScreening sập) → đơn **vẫn được lưu**, hiện `ScreeningStatus = Pending` (RB9)
- **Kết quả**: có bản ghi Application mới, ứng viên nhìn thấy điểm và tóm tắt AI

### UC-03: HR chạy sàng lọc AI hàng loạt

- **Yêu cầu** (`phan-tich.md`): FR-11, FR-12, FR-19, FR-22 · NFR-07, NFR-08, NFR-09

- **Tác nhân**: HR
- **Tiền điều kiện**: HR sở hữu tin, có ≥ 1 hồ sơ chưa chấm
- **Luồng chính**:
  1. HR mở màn "Ứng viên của tin X"
  2. Bấm "Chạy sàng lọc AI cho tất cả chưa chấm"
  3. Hệ thống tạo `ScreeningJob(jobId, targetCount=200)`, enqueue mỗi ứng viên
  4. Trả 202 Accepted + `screeningJobId`
  5. UI hiện progress bar polling `GET /screening-jobs/{id}` mỗi 2s
  6. Khi xong: bảng ứng viên tự sắp xếp theo điểm giảm dần
- **Luồng phụ**:
  - Vài hồ sơ CV lỗi → status = "Không chấm được", vẫn hiện trong danh sách
  - LLM hết quota → rơi xuống EmbeddingAdapter → KeywordAdapter (adapter cuối luôn chạy được)
- **Kết quả**: mỗi Application có `AiScore` (hoặc trạng thái "Không chấm được")

### UC-04: HR xếp phỏng vấn + AI gợi ý câu hỏi

- **Yêu cầu** (`phan-tich.md`): FR-15

- **Tác nhân**: HR
- **Tiền điều kiện**: Application chưa kết thúc (`Applied`, `Screening` hoặc `Interview`); HR sở
  hữu tin. Hẹn phỏng vấn tự đưa đơn `Applied`/`Screening` sang `Interview` (`contracts.md` 8.3)
- **Luồng chính**:
  1. HR bấm "Hẹn phỏng vấn" trên một ứng viên
  2. Nhập thời gian, hình thức (online/onsite), người phỏng vấn
  3. Bấm "Gợi ý câu hỏi" → gọi `IInterviewQuestionGenerator` với CV + JD
  4. AI trả về 8–12 câu hỏi, chia nhóm (chuyên môn, tình huống, hành vi)
  5. HR có thể sửa/xóa/thêm câu hỏi tự viết
  6. Lưu `Interview` + câu hỏi **trước**, rồi mới gửi email mời phỏng vấn qua `IEmailSender`
- **Luồng phụ**:
  - AI lỗi → dùng `TemplateInterviewQuestionAdapter` (câu hỏi mẫu theo vị trí)
  - HR có thể bỏ qua bước AI, nhập câu hỏi thủ công
  - **SMTP lỗi → buổi phỏng vấn VẪN được lưu.** Gửi email là việc phụ, không nằm trong
    transaction. Hệ thống đánh dấu `email_sent = false` và hiện nút "Gửi lại lời mời" cho HR.
    Không bao giờ rollback một buổi phỏng vấn chỉ vì không gửi được mail
  - Dev/demo dùng container MailHog, xem mail ở `http://localhost:8025` — không gửi ra Internet
- **Kết quả**: Interview được lưu, câu hỏi đính kèm, ứng viên nhận email (hoặc HR gửi lại sau)

### UC-05: Ứng viên xem điểm phù hợp trước khi nộp

- **Yêu cầu** (`phan-tich.md`): FR-06, FR-19, FR-22, FR-27, FR-28 · NFR-06, NFR-07, NFR-10

- **Tác nhân**: Ứng viên
- **Tiền điều kiện**: Đăng nhập, đã có CV
- **Kiểu gọi**: **ĐỒNG BỘ** — `POST /api/ai/score-preview` trả thẳng `200 OK`, timeout cứng
  30 giây. Đây là **ngoại lệ có chủ đích** của ADR-2 (sàng lọc lô thì bất đồng bộ), vì đây chỉ
  là một cặp CV↔JD và giá trị của nó nằm ở chỗ trả lời ngay trên màn hình. Lý do đầy đủ ở
  `architecture.md` ADR-2.
- **Luồng chính**:
  1. Ứng viên xem chi tiết tin
  2. Chọn CV muốn dùng
  3. Bấm "Xem độ phù hợp"
  4. Hệ thống tra `aiscreening.ai_score_cache` theo
     `CacheKey(cvText, jdText, modelVersion, promptVersion)`
     - **Trúng cache** → trả ngay, **không trừ hạn mức** (không tốn tiền thì không tính)
     - **Trượt cache** → kiểm tra hạn mức trước, rồi mới chấm mới và ghi cache
  5. Hiển thị: điểm 0–100, bảng từng yêu cầu của tin (Có / Chưa rõ / Chưa thấy) kèm đoạn trích
     trong CV (FR-27), **nhãn nguồn điểm** (AI / Ngữ nghĩa / Từ khoá) và số lượt còn lại trong ngày
  6. Nếu CV khác của ứng viên đã ghi kỹ năng còn thiếu → nêu tên CV đó, cho chọn ngay (FR-28; so từ
     khoá, không trừ lượt)
- **Luồng phụ**:
  - Ứng viên chấm lại nhiều lần cùng CV+JD → tất cả trúng cache, không tốn tiền, không trừ lượt
  - **Hết hạn mức 20 lượt/ngày** → `429`, hiện thời điểm reset. Ứng viên vẫn nộp đơn được bình
    thường; preview là tiện ích, không phải điều kiện để ứng tuyển
  - **Quá 30 giây** → rơi xuống `KeywordScoringAdapter`, vẫn trả điểm, nhãn ghi rõ "Từ khoá"
  - CV chưa trích xuất được text → báo "chưa chấm được CV này", gợi ý chọn CV khác
- **Kết quả**: ứng viên biết được có nên nộp hay không, và biết con số đó đáng tin đến mức nào

### UC-06: Quên mật khẩu

- **Yêu cầu** (`phan-tich.md`): FR-02 · NFR-02

- **Tác nhân**: Ứng viên hoặc HR
- **Tiền điều kiện**: không (chưa đăng nhập được)
- **Luồng chính**:
  1. Người dùng nhập email ở màn "Quên mật khẩu"
  2. Hệ thống **luôn trả `204 No Content`**, bất kể email có tồn tại hay không — không để
     kẻ tấn công dò xem địa chỉ nào đã đăng ký
  3. Nếu email có thật: sinh token ngẫu nhiên, lưu **hash** của token vào
     `identity.password_reset_tokens` (hết hạn 30 phút), gửi link qua `IEmailSender`
  4. Người dùng mở link → nhập mật khẩu mới → `POST /api/auth/reset-password`
  5. Hệ thống kiểm tra token: còn hạn, chưa dùng, khớp hash → đổi mật khẩu,
     đánh dấu `used_at`, **vô hiệu mọi token còn lại** của user đó
- **Luồng phụ**:
  - Token hết hạn hoặc đã dùng → báo lỗi chung "link không hợp lệ hoặc đã hết hạn", yêu cầu
    gửi lại. Không nói rõ là lỗi nào
  - SMTP lỗi → ghi log, người dùng thử lại sau. Không lộ lỗi hạ tầng ra màn hình
- **Kết quả**: đổi được mật khẩu mà không cần admin can thiệp

### UC-12: Ứng viên xoá tài khoản và dữ liệu cá nhân

- **Yêu cầu** (`phan-tich.md`): FR-09 · RB10

Bổ sung sau khảo sát v2 (NC-12): Luật Bảo vệ dữ liệu cá nhân và Nghị định 356/2025/NĐ-CP (hiệu lực
01/01/2026, thay NĐ 13/2023) cho chủ thể dữ liệu quyền yêu cầu xoá dữ liệu của mình.

- **Tác nhân**: Ứng viên (chỉ vai Ứng viên — tài khoản HR sở hữu tin của tổ chức, do Quản trị viên khoá)
- **Tiền điều kiện**: đã đăng nhập
- **Luồng chính**:
  1. Ứng viên mở "Tài khoản" → đọc rõ cái gì bị xoá, cái gì được giữ
  2. Nhập lại mật khẩu, tích "Tôi hiểu việc này không hoàn tác được" → `POST /api/me/delete`
  3. Hệ thống, trong **một** lần lưu:
     - `users`: email → `deleted-<id>@erased.invalid`, họ tên → "Tài khoản đã xoá", mật khẩu →
       hash của chuỗi ngẫu nhiên đã bỏ đi, khoá tài khoản, đổi `security_stamp`
     - `candidates`: xoá họ tên, điện thoại, địa chỉ
     - `cvs`: CV chưa nộp → xoá dòng; CV đã nộp → giữ dòng, xoá tên, nội dung trích xuất, đường dẫn
     - `applications`: giữ trạng thái + thời điểm, xoá ghi chú HR
     - vô hiệu mọi token đặt lại mật khẩu
  4. Sau khi lưu xong mới xoá file CV trên đĩa
  5. Trả số CV và số hồ sơ đã xử lý; giao diện đăng xuất ngay
- **Luồng phụ**:
  - Sai mật khẩu → `400`, không đổi gì (không trả `401` để giao diện không hiểu nhầm là hết phiên)
  - Tài khoản HR/Admin → `403`
  - Xoá file lỗi → ghi log, không báo lỗi cho người dùng (DB đã không còn trỏ tới file)
- **Vì sao "xoá dữ liệu" mà không xoá dòng**: `users` và `applications` không xoá vật lý
  (ràng buộc 5, FK `Restrict`) — lịch sử tuyển dụng là dữ liệu của tổ chức. Sau UC-12 các dòng
  còn lại không trỏ được tới một con người cụ thể.
- **Cái được giữ và lý do**: điểm AI, câu hỏi phỏng vấn sinh từ `AnonymizedCv` (đã gỡ PII, ADR-3);
  đánh giá phỏng vấn của HR (hồ sơ nghiệp vụ của tổ chức — **hạn chế đã biết**: ô nhận xét là văn
  bản tự do, HR được nhắc không ghi thông tin cá nhân vào đây).
- **Kết quả**: ứng viên không đăng nhập lại được; có thể đăng ký lại bằng chính email cũ; HR vẫn
  thấy hồ sơ trong tin nhưng tên là "Ứng viên đã xoá dữ liệu", không có email, không tải được CV.

### UC-13: Xoá hồ sơ hết thời hạn lưu trữ (mới, 19/12/2026)

Bổ sung sau khảo sát bản chốt (`khao-sat.md` 2.6): Luật Bảo vệ dữ liệu cá nhân 2025 yêu cầu nhà tuyển dụng
xoá dữ liệu của ứng viên không trúng tuyển. Thực hiện FR-21, RB10. Cài đặt: `RetentionService`, `RetentionWorker`.

- **Tác nhân**: Bộ hẹn giờ (Worker), chạy hằng ngày
- **Tiền điều kiện**: thời hạn cấu hình; mặc định 30 ngày sau "Từ chối", 12 tháng nếu ứng viên đã đồng ý giữ hồ sơ (QĐ-C1, `phan-tich.md` 3.9)
- **Luồng chính**:
  1. Tìm các `Application` ở trạng thái **Từ chối** có thời điểm chuyển trạng thái cũ hơn thời hạn áp dụng cho hồ sơ đó (30 ngày, hoặc 12 tháng nếu có đồng ý chưa bị rút)
  2. Với mỗi hồ sơ: xoá ghi chú HR; với CV chỉ dùng cho hồ sơ này và ứng viên không còn dùng → xoá nội
     dung trích xuất và file như UC-12; giữ trạng thái, thời điểm, điểm AI (đã sinh từ `AnonymizedCv`)
  3. Lưu một lần; sau khi lưu mới xoá file trên đĩa
  4. Ghi log số hồ sơ đã xử lý
- **Luồng phụ**:
  - CV còn dùng cho hồ sơ khác chưa hết hạn → giữ CV, chỉ xoá phần riêng của hồ sơ này
  - CV còn là CV mặc định của ứng viên → giữ cho ứng viên, HR không còn mở được
  - Chạy lại nhiều lần không làm gì thêm (idempotent)
  - Lỗi (ví dụ database chưa sẵn sàng lúc khởi động) → thử lại sau 1 phút
- **Kết quả**: HR vẫn thấy hồ sơ trong thống kê nhưng không còn đọc được nội dung CV

### UC-14: Báo kết quả cho ứng viên (mới, 23/12/2026)

- **Yêu cầu** (`phan-tich.md`): FR-25, FR-26
- **Tác nhân**: HR chủ tin; người nhận là ứng viên
- **Luồng chính**:
  1. HR mở hồ sơ lần đầu → hệ thống ghi thời điểm; ứng viên thấy "Nhà tuyển dụng đã xem hồ sơ ngày …"
  2. HR bấm **Nhận** hoặc **Từ chối**; nếu từ chối thì chọn lý do. Màn hình nói rõ ứng viên sẽ thấy lý do này
  3. Hệ thống lưu trạng thái **trước**, rồi mới gửi email, ngoài transaction
  4. Ứng viên nhận email và thấy lý do ở "Hồ sơ đã nộp"
- **Luồng phụ**:
  - HR bỏ chọn "Gửi email" → chỉ đổi trạng thái; gửi sau được bằng nút "Gửi email kết quả"
  - Máy chủ mail lỗi → trạng thái vẫn lưu, màn hình báo chưa gửi được; gửi lại trả `502` nếu vẫn lỗi
  - Chọn "Không nêu lý do cụ thể" → email không có dòng lý do
  - Hồ sơ đã ẩn danh (UC-13) hoặc ứng viên đã xoá tài khoản (UC-12) → không gửi
- **Không làm**: hẹn giờ gửi email. Từ chối là trạng thái cuối nên hoãn gửi không giúp hoàn tác

## 7. Ràng buộc và phi chức năng

> Bảng đầy đủ có mã và tiêu chí đo: `phan-tich.md` 3.5 (NFR-01…NFR-14). Mục này giữ lại phần giải thích.

- **Bảo mật:** Ứng viên chỉ được đọc/ghi trên `candidate_id = user.candidate_id` của mình. HR
  chỉ được thao tác trên tin mà mình là owner. (RB8)
- **PII:** Không CV thô nào được gửi lên LLM. Chỉ `AnonymizedCv` (không tên, SĐT, email, địa
  chỉ, tên trường học cụ thể, tên công ty cụ thể — chỉ giữ kỹ năng, kinh nghiệm, mô tả công
  việc). (RB3)
- **Chi phí:** Cache mọi lượt chấm ở `aiscreening.ai_score_cache` theo `CacheKey`. Rate-limit
  ứng viên preview 20 lượt/ngày, HR 5 lô/ngày — bộ đếm ở `aiscreening.ai_usage_quotas`. Trúng
  cache không trừ lượt. (RB2)
- **UX chờ:** Thao tác hàng loạt (sàng lọc lô) bắt buộc bất đồng bộ + progress bar. Thao tác
  đơn lẻ (preview một CV) được phép đồng bộ nhưng **phải có timeout cứng 30s** và phải hiện
  trạng thái chờ. Không màn hình nào được treo vô hạn.
- **Tính chính trực của điểm AI:** mọi chỗ hiển thị điểm **phải kèm nguồn** (`AdapterUsed`:
  AI / Ngữ nghĩa / Từ khoá). Ba tầng fallback cho ba thang điểm khác nhau; hiện con số trần
  sẽ khiến HR so sánh hai đại lượng không cùng đơn vị. Xem `ai-integration.md` mục 5.
