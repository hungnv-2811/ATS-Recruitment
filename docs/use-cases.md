# Use case

> TV2 phụ trách tài liệu này. Cập nhật 24/12/2026 theo `phan-tich.md`: mỗi use case ghi mã FR/NFR;
> UC-14–UC-18 bổ sung tạo CV, tiện ích tin tuyển dụng, ảnh tin và quyền riêng tư khi xem lịch phỏng vấn.

## 1. Tác nhân

| Tác nhân | Vai | Mô tả |
|---|---|---|
| **Ứng viên** | Chủ thể nghiệp vụ | Người bên ngoài, đăng ký tài khoản, quản lý nhiều CV, tự ứng tuyển vào tin |
| **HR** | Chủ thể nghiệp vụ | Người của tổ chức tuyển dụng: đăng tin, quản lý ứng viên, sàng lọc, phỏng vấn |
| Quản trị viên | Vai kỹ thuật | Quản lý tài khoản, phân quyền — không tham gia nghiệp vụ tuyển dụng |
| Dịch vụ AI, máy chủ email | Hệ thống ngoài | AI chỉ nhận `AnonymizedCv`; email gửi đặt lại mật khẩu, lời mời phỏng vấn |
| Bộ hẹn giờ (Worker) | Hệ thống trong | Chạy UC-13 hằng ngày (mặc định tắt) |

## 2. Use case chính

### 2.1. Ứng viên

```
Ứng viên
  ├── Đăng ký / đăng nhập
  ├── Quên mật khẩu → nhận email đặt lại (token hết hạn 30 phút, dùng 1 lần)
  ├── Quản lý CV (nhiều CV cùng lúc)
  │     ├── Upload CV mới (PDF/DOCX), đặt tên lúc tải, đồng ý xử lý dữ liệu (FR-23)
  │     ├── Tạo CV ngay trên trang (UC-14, FR-33)
  │     ├── Chọn CV mặc định
  │     ├── Xem / tải lại CV của mình
  │     └── Xóa CV
  ├── Xem danh sách tin tuyển dụng
  │     └── Tìm theo từ khoá, lọc theo địa điểm / hình thức
  ├── Xem chi tiết tin (kèm việc làm liên quan)
  ├── Lưu / bỏ lưu tin, xem "Tin đã lưu"
  ├── Theo dõi / bỏ theo dõi HR đăng tin, xem "HR đang theo dõi" và tin đang mở của họ
  ├── Ứng tuyển: chọn 1 trong các CV → nộp
  │     └── AI chấm % phù hợp trước khi nộp (xem để cân nhắc) — UC-05
  ├── Xem lịch sử ứng tuyển
  │     └── Xem trạng thái từng hồ sơ đã nộp
  ├── Xem điểm phù hợp & tóm tắt của mình
  └── Xoá tài khoản và dữ liệu cá nhân (UC-12, NĐ 356/2025)
```

### 2.2. HR

```
HR
  ├── Đăng nhập / quên mật khẩu
  ├── Đăng / sửa / đóng tin tuyển dụng (kèm hạn ứng tuyển, quyền lợi — không bắt buộc)
  ├── Tải lên / thay / xoá ảnh của tin mình (máy chủ xoá EXIF/GPS trước khi lưu)
  ├── Xem danh sách ứng viên đã nộp vào tin mình quản lý
  │     └── Xem điểm AI (nếu đã chấm) — xếp hạng theo điểm
  ├──  Khởi chạy sàng lọc AI cho tin (nền, hàng loạt)
  ├── Theo dõi tiến độ sàng lọc (đã xong 180/300)
  ├── Xem chi tiết hồ sơ ứng viên
  │     ├── Xem CV (bản gốc)
  │     ├── Xem tóm tắt AI + điểm phù hợp + lý do
  │     └── (ghi chú nhập kèm khi chuyển trạng thái)
  ├── Chuyển trạng thái ứng tuyển (theo state machine)
  ├── Xếp lịch phỏng vấn
  │     └──  AI sinh bộ câu hỏi phỏng vấn từ JD + CV
  ├── Nhập đánh giá sau phỏng vấn
  └── Xem báo cáo & thống kê
```

### 2.3. Quản trị viên

```
Quản trị viên
  ├── Quản lý tài khoản (khoá/mở, đổi vai trò)
  └── Xem báo cáo toàn hệ thống
```

### 2.4. Hệ thống

```
Bộ hẹn giờ (Worker)
  ├── Xoá / ẩn danh hồ sơ bị Từ chối quá thời hạn lưu trữ (UC-13, mặc định tắt)
  └── Ghi nhật ký mỗi lần chấm điểm (FR-19, chạy trong UC-02, UC-03, UC-05)
```

## 3. Sơ đồ use case (mermaid)

```mermaid
graph LR
    Candidate[Ứng viên]
    HR[HR]
    Admin[Quản trị viên]
    Timer[Bộ hẹn giờ]

    Candidate --> CV[UC-01 Tải và quản lý CV]
    Candidate --> TaoCV[UC-14 Tạo CV trên trang]
    Candidate --> XemTin[UC-15 Xem, lưu tin, tin liên quan]
    Candidate --> TheoDoi[UC-16 Theo dõi HR]
    Candidate --> Nop[UC-02 Ứng tuyển]
    Candidate --> XemDiem[UC-05 Xem trước điểm]
    Candidate --> HoSo[UC-18 Xem hồ sơ đã nộp, tin đã đóng]
    Candidate --> QuenMK[UC-06 Quên mật khẩu]
    Candidate --> XoaTK[UC-12 Xoá tài khoản]

    HR --> DangTin[Đăng tin]
    HR --> Anh[UC-17 Quản lý ảnh tin]
    HR --> SangLoc[UC-03 Sàng lọc AI]
    HR --> PhongVan[UC-04 Xếp phỏng vấn + AI gợi ý câu hỏi]
    HR --> ChuyenTT[Chuyển trạng thái]
    HR --> BaoCao[Xem báo cáo]
    HR --> QuenMK

    Admin --> TaiKhoan[Quản lý tài khoản]
    Timer --> HetHan[UC-13 Xoá hồ sơ hết hạn]

    Nop -.gọi.-> Cham[AI chấm phù hợp]
    XemDiem -.gọi.-> Cham
    SangLoc -.gọi.-> Cham
    PhongVan -.gọi.-> CauHoi[AI sinh câu hỏi]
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
  3. Nhập tên CV (ví dụ "CV Backend Java 2026"), tích đồng ý xử lý dữ liệu (không tích sẵn). Máy chủ từ chối `400` nếu thiếu
     hoặc sai phiên bản nội dung đồng ý; lưu `consented_at`, `consent_version`. Tạo CV trên trang (UC-14) cũng vậy
  4. Hệ thống lưu file, tạo bản ghi `Cv`
  5. Hệ thống trích xuất text **đồng bộ ngay lúc upload** (file ≤ 5 MB nên nhanh) và lưu
     `cvs.extracted_text` — chốt ở `contracts.md` 8.2 (lệch so với bản đầu "trích nền": đồng bộ
     thì CV vừa upload đã dùng được để preview/nộp, không cần thêm hàng đợi)
  6. CV đầu tiên của ứng viên tự thành CV mặc định
- **Luồng phụ**:
  - File > 5 MB hoặc không phải PDF/DOCX → báo lỗi `400`
  - File không đọc được text → cho phép nhưng `HasText = false` (cột `extracted_text` rỗng), AI sẽ không chấm được
  - Xoá CV đã dùng để nộp đơn → `409`; xoá CV mặc định → CV mới nhất còn lại thành mặc định
- **CV tải lên trước khi có FR-23**: không tự được coi là đã đồng ý — chưa xem trước điểm, chưa nộp, HR chạy lô không chấm,
  cho tới khi ứng viên bấm "Tôi đồng ý với CV này" (`POST /api/me/cvs/{id}/consent`)
- **Kết quả**: CV xuất hiện trong danh sách CV của ứng viên

### UC-02: Ứng viên ứng tuyển vào tin

- **Yêu cầu** (`phan-tich.md`): FR-07, FR-23

- **Tác nhân**: Ứng viên
- **Tiền điều kiện**: Đã đăng nhập, có ít nhất 1 CV, tin đang mở và chưa quá hạn (hết ngày hạn, giờ Việt Nam)
- **Luồng chính**:
  1. Ứng viên xem chi tiết tin
  2. Bấm "Ứng tuyển"
  3. Chọn 1 CV trong danh sách CV của mình (mặc định là CV default); CV phải đã có đồng ý. Có ô tuỳ chọn, không tích sẵn:
     "giữ hồ sơ của đơn này 12 tháng nếu bị từ chối" (rút lại được ở "Hồ sơ đã nộp")
  4. Xác nhận → hệ thống tạo bản ghi `Application(candidateId, jobId, cvId, status=Đã nộp)`
  5. Hệ thống enqueue sàng lọc AI cho `Application` này
  6. Trang chi tiết báo đã nộp; Worker chấm nền, điểm hiện ở "Hồ sơ đã nộp" khi mở/tải lại trang
- **Luồng phụ**:
  - Đã ứng tuyển tin này rồi → `409` (mỗi ứng viên một đơn/tin). *Lệch so với bản đầu "hỏi có
    muốn thay CV không": phase 1 chưa làm đổi CV của đơn đã nộp — đơn có thể đã được AI chấm
    theo CV cũ.*
  - Chưa có CV → chuyển sang màn upload CV trước
  - Tin quá hạn → trang chi tiết báo hết hạn, không cho nộp; gọi thẳng API → `400`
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

- **Yêu cầu** (`phan-tich.md`): FR-06, FR-19, FR-22 · NFR-06, NFR-07, NFR-10

- **Tác nhân**: Ứng viên
- **Tiền điều kiện**: Đăng nhập, đã có CV, tin đang mở và chưa quá hạn (quá hạn → `404`)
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
  5. Hiển thị: điểm 0–100, kỹ năng match, kỹ năng thiếu, **nhãn nguồn điểm**
     (AI / Ngữ nghĩa / Từ khoá) và số lượt còn lại trong ngày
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

- **Yêu cầu** (`phan-tich.md`): FR-09, FR-19 · RB10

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
     - `saved_jobs`: xoá hết tin đã lưu
     - `followed_hrs`: xoá hết HR đang theo dõi
     - `scoring_logs` (dữ liệu giả danh): đặt `user_id`, `cv_id`, `application_id` = `NULL`, thêm `anonymized_at` (QĐ-D6)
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
xoá dữ liệu của ứng viên không trúng tuyển. Thực hiện FR-21, RB10.

**Mặc định tắt** vì xoá không hoàn tác được. Chủ dự án bật bằng `Retention:Mode` (Docker: `RETENTION_MODE`):
`DryRun` chỉ đếm và ghi log; `Delete` mới sửa dữ liệu. Nên chạy `DryRun` trước: hồ sơ Từ chối có từ trước migration được
lấy `updated_at` làm thời điểm từ chối nên có thể đến hạn ngay.

- **Tác nhân**: Bộ hẹn giờ (Worker), chạy hằng ngày
- **Tiền điều kiện**: thời hạn cấu hình; mặc định 30 ngày sau "Từ chối", 12 tháng nếu ứng viên đã đồng ý giữ hồ sơ (QĐ-C1, `phan-tich.md` 3.9)
- **Luồng chính**:
  1. Tìm các `Application` ở trạng thái **Từ chối** có thời điểm chuyển trạng thái cũ hơn thời hạn áp dụng cho hồ sơ đó (30 ngày, hoặc 12 tháng nếu có đồng ý chưa bị rút)
  2. Với mỗi hồ sơ: xoá ghi chú HR; đặt `anonymized_at` (HR không còn thấy tên, email, file CV);
     CV không còn đơn nào khác dùng **và không phải CV mặc định** → xoá tên, nội dung trích xuất và file như UC-12; giữ
     trạng thái, thời điểm, điểm AI (đã sinh từ `AnonymizedCv`)
  3. Lưu một lần; sau khi lưu mới xoá file trên đĩa
     Trong cùng lần lưu, cắt `user_id`, `cv_id`, `application_id` ở `scoring_logs` của: dòng thuộc đơn đó, dòng xem trước
     của chính ứng viên cho tin đó, và mọi dòng của CV bị xoá nội dung. Dòng xem trước **tin khác** bằng CV còn giữ không
     bị đụng (ứng viên còn dùng); xem trước mới sau đó là dữ liệu mới
  4. Ghi log số hồ sơ, số CV, số hồ sơ bỏ qua — không có gì định danh ai
- **Luồng phụ**:
  - CV còn dùng cho hồ sơ khác chưa hết hạn → giữ CV, chỉ xoá phần riêng của hồ sơ này
  - Không thấy file CV trên đĩa (Worker trỏ sai thư mục) → bỏ qua hồ sơ đó, lần sau làm lại
  - Rút đồng ý sau khi đã bị từ chối → đến hạn ngay ở lần chạy kế tiếp
  - Chạy lại nhiều lần không làm gì thêm (idempotent)
- **Kết quả**: HR vẫn thấy hồ sơ trong thống kê nhưng không còn đọc được nội dung CV

### UC-14: Ứng viên tạo CV trên trang (mới, 24/12/2026)

- **Yêu cầu** (`phan-tich.md`): FR-33
- **Tác nhân**: Ứng viên
- **Tiền điều kiện**: Đã đăng nhập
- **Luồng chính**:
  1. Ứng viên mở "CV của tôi" → "Tạo CV trực tiếp"
  2. Điền: tên gợi nhớ, họ tên, email, điện thoại (bắt buộc); ngày sinh, địa chỉ, mục tiêu; các mục học vấn và
     kinh nghiệm; kỹ năng và chứng chỉ (mỗi dòng một mục)
  3. Máy chủ kiểm dữ liệu, sinh DOCX tiếng Việt, rồi đi **đúng luồng lưu của UC-01** (lưu file, trích văn bản,
     CV đầu tiên thành mặc định)
  4. CV hiện trong danh sách: chấm thử, nộp đơn, đặt mặc định, tải về, xoá như CV tải lên
- **Luồng phụ**:
  - Thiếu trường bắt buộc, quá độ dài, quá số mục, ký tự không chứa được trong XML, email/điện thoại/ngày sinh
    sai → `400` kèm tên trường; không tạo CV; form giữ nguyên nội dung đang điền
  - Email chỉ gồm chữ, số, `. _ + -`; điện thoại là số Việt Nam (`0…` hoặc `+84…`) — đây là các dạng bộ ẩn danh
    gỡ được trọn vẹn
- **Giới hạn đã biết**:
  - Không lưu nháp (rời trang là mất), không sửa CV đã tạo, một bố cục duy nhất, chỉ DOCX nên không xem trước
    trong trình duyệt (tải về để xem)
  - Ẩn danh gỡ họ tên, email, điện thoại, địa chỉ, ngày sinh ở phần liên hệ **và các lần viết lại** trong ô tự
    do. Ẩn danh bằng luật không bảo đảm hết (ví dụ tên người khác trong mô tả, tên trường không có từ khoá) —
    danh sách giới hạn ở `ai-integration.md` mục 3, chung với CV tải lên
- **Kết quả**: một CV DOCX; dữ liệu form không được lưu riêng

### UC-15: Ứng viên xem tin, lưu tin và mở tin liên quan

- **Yêu cầu** (`phan-tich.md`): FR-05, FR-29, FR-30
- **Tác nhân**: Khách chưa đăng nhập, Ứng viên; HR chủ tin xem tin nháp/đóng của mình
- **Luồng chính**:
  1. Người dùng tìm/lọc danh sách tin đang mở, chưa quá hạn; mở trang chi tiết để xem mô tả, yêu cầu, quyền lợi, hạn và ảnh nếu có.
  2. Ứng viên lưu/bỏ lưu tin; trang “Tin đã lưu” giữ cả tin đóng/hết hạn nhưng chỉ cho xem nội dung khi còn quyền.
  3. Hệ thống gợi ý tin liên quan còn mở, chưa quá hạn (trang chi tiết hiện 5, API cho tối đa 20), xếp theo hình thức, địa điểm và từ khoá; không gọi AI.
  4. HR xem được bản nháp/đóng của chính mình; ứng viên chỉ xem tin đóng nếu đã nộp đơn vào tin đó.
- **Luồng phụ**: tin quá hạn không xuất hiện ở danh sách công khai, không nhận đơn; tin đã lưu nhưng không đủ quyền xem trả trạng thái hạn chế, không lộ nội dung.

### UC-16: Ứng viên theo dõi HR và xem tin của HR đó

- **Yêu cầu** (`phan-tich.md`): FR-31
- **Tác nhân**: Ứng viên
- **Luồng chính**: từ chi tiết tin lấy HR đăng tin → theo dõi/bỏ theo dõi → mở danh sách HR đang theo dõi và xem trang tin mở, chưa quá hạn của họ.
- **Kết quả**: quan hệ theo dõi được lưu; hệ thống không gửi email/thông báo khi HR đăng tin.

### UC-17: HR quản lý ảnh tin tuyển dụng

- **Yêu cầu** (`phan-tich.md`): FR-32
- **Tác nhân**: HR chủ tin
- **Luồng chính**: chọn PNG/JPEG/WebP tối đa 2 MB → máy chủ kiểm cấu trúc file thật và chỉ giữ các đoạn dữ liệu cho phép để bỏ EXIF/GPS, XMP, comment (không giải mã hay nén lại điểm ảnh) → gắn ảnh hoặc thay ảnh hiện tại ở trang sửa tin; HR có thể xoá ảnh.
- **Luồng phụ**: sai định dạng/nội dung/kích thước → từ chối; tin đã đóng chỉ còn xoá được ảnh; ảnh tin đóng không công khai; chỉ HR chủ tin được tải/thay/xoá.

### UC-18: Xem tin đã đóng đã nộp và xem lịch phỏng vấn không lộ đánh giá

- **Yêu cầu** (`phan-tich.md`): FR-05, FR-08
- **Tác nhân**: Ứng viên đã nộp vào tin, HR chủ tin
- **Luồng chính**: ứng viên mở lịch sử ứng tuyển → xem chi tiết tin đã đóng mình từng nộp. Lịch buổi phỏng vấn lấy được qua `GET /api/applications/{id}/interviews`; web hiện lịch (giờ, hình thức, địa chỉ/link, người phỏng vấn) ngay trong "Hồ sơ đã nộp".
- **Quyền riêng tư**: API trả `Evaluation = null` cho ứng viên; chỉ HR chủ tin đọc đánh giá. Ứng viên vẫn xem trạng thái hồ sơ của mình.

UC-15, UC-16 — xem, lưu, theo dõi:

```mermaid
sequenceDiagram
    actor C as Ứng viên
    participant W as ATS.Web
    participant A as ATS.Api
    participant S as JobService
    participant DB as PostgreSQL
    C->>W: Mở chi tiết tin
    W->>A: GET /api/jobs/{id}
    A->>S: GetAsync
    S->>DB: Đọc tin, kiểm quyền xem
    A-->>W: 200 JobDto hoặc 404
    W->>A: GET /api/jobs/{id}/related?take=5
    A->>S: RelatedAsync
    S->>DB: Đọc tin Open, chưa quá hạn
    S->>S: Xếp theo hình thức, địa điểm, từ khoá
    A-->>W: Tối đa 5 tin
    W->>A: GET /api/jobs/{id}/hr
    A-->>W: HR đăng tin
    C->>W: Bấm lưu tin
    W->>A: PUT /api/me/saved-jobs/{jobId}
    A->>S: SaveAsync
    S->>DB: Ghi saved_jobs (gọi lại không nhân đôi)
    A-->>W: 204
    C->>W: Bấm theo dõi HR
    W->>A: PUT /api/me/followed-hrs/{hrId}
    A->>S: FollowHrAsync
    S->>DB: Ghi followed_hrs
    A-->>W: 204
```

UC-18 — tin đã đóng và lịch phỏng vấn:

```mermaid
sequenceDiagram
    actor C as Ứng viên
    actor H as HR chủ tin
    participant W as ATS.Web
    participant A as ATS.Api
    participant DB as PostgreSQL
    C->>W: Từ "Hồ sơ đã nộp" mở tin đã đóng
    W->>A: GET /api/jobs/{id}
    A->>DB: Tin Closed, người gọi có đơn vào tin?
    A-->>W: 200 (không có đơn thì 404)
    C->>W: Mở "Hồ sơ đã nộp"
    W->>A: GET /api/applications/{id}/interviews
    A->>DB: Đơn của người gọi? Đọc interviews
    A-->>W: Lịch hẹn, evaluation = null
    H->>W: Nhập đánh giá
    W->>A: POST /api/interviews/{id}/evaluations
    A->>DB: Kiểm HR chủ tin, ghi evaluations
    A-->>W: 201
```

UC-14 — tạo CV:

```mermaid
sequenceDiagram
    actor C as Ứng viên
    participant W as ATS.Web
    participant A as ATS.Api
    participant S as CvService
    participant F as FileStorage
    participant DB as PostgreSQL
    C->>W: Điền biểu mẫu tạo CV
    W->>A: POST /api/me/cvs/form
    A->>S: CreateAsync
    S->>S: CvForm.Normalize kiểm dữ liệu
    alt dữ liệu sai
        A-->>W: 400 kèm tên trường
    else hợp lệ
        S->>S: ICvDocumentWriter sinh DOCX
        S->>F: Lưu file (đi luồng UC-01)
        S->>S: Trích văn bản
        S->>DB: Ghi cvs
        A-->>W: 201 CvDto
    end
```

UC-17 — ảnh tin:

```mermaid
sequenceDiagram
    actor H as HR chủ tin
    participant W as ATS.Web
    participant A as ATS.Api
    participant S as JobService
    participant F as FileStorage
    participant DB as PostgreSQL
    H->>W: Chọn ảnh ở trang sửa tin
    W->>A: PUT /api/jobs/{id}/image
    A->>S: SetImageAsync
    S->>DB: Tin có thuộc HR này?
    S->>S: Giới hạn 2 MB, JobImage.Clean bỏ metadata (không nén lại điểm ảnh)
    alt không hợp lệ hoặc tin đã đóng
        A-->>W: Lỗi, ảnh cũ giữ nguyên
    else hợp lệ
        S->>F: Lưu ảnh đã lọc
        S->>DB: Cập nhật jobs.image_path
        S->>F: Xoá ảnh cũ (nếu có)
        A-->>W: 204
    end
```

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
