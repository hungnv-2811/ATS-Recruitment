# Chương 3 — Phân tích yêu cầu

> Bản 19/12/2026 · Nhóm 3 · Gốc: `khao-sat.md` (chốt 19/12/2026). Giữ cấu trúc 3.1–3.5 và mã RB1–RB9 của
> báo cáo `BaoCao_ATS_Nhom3.docx` để đồng bộ; bổ sung mã yêu cầu (FR, NFR), RB10, truy vết về khảo sát và
> trạng thái so với code hiện tại. Đặc tả từng use case: `use-cases.md`.
>
> Cột **Trạng thái** chỉ là đánh giá hiện trạng, **chưa phải quyết định giữ code**. Quyết định Giữ / Sửa
> chốt ở giai đoạn Thiết kế, sau khi nhóm duyệt tài liệu này. `ra-soat.md` đã SUPERSEDED (QĐ-D1); chỉ còn
> dùng bảng S1–S9 của nó để chỉ chỗ code đang nợ.
>
> **Về mã số:** mã FR, UC giữ nguyên theo thứ tự ra đời, không đánh lại, vì `use-cases.md`, test và code đã
> tham chiếu. Vì vậy có chỗ "nhảy số": FR-23 nằm ở nhóm Ứng viên (thêm sau FR-22); UC-07…UC-11 không tồn
> tại (các use case cũ đã gộp vào UC-01…UC-06 hoặc bỏ khỏi phạm vi, xem §3.2 e); UC-12, UC-13 thêm từ
> khảo sát pháp lý.

## 3.1. Tác nhân

| Tác nhân | Loại | Mô tả |
|---|---|---|
| Ứng viên | Nghiệp vụ | Đăng ký, quản lý/tạo nhiều CV, xem tin mở và tin đã ứng tuyển kể cả khi đóng, lưu tin, theo dõi HR, xem trước điểm, ứng tuyển, xem trạng thái hồ sơ (lịch phỏng vấn: API trả, không kèm đánh giá HR; web hiện lịch ở "Hồ sơ đã nộp"), xoá dữ liệu của mình |
| HR | Nghiệp vụ | Đăng tin, sàng lọc, xếp hạng, phỏng vấn, đánh giá, chuyển trạng thái |
| Quản trị viên | Kỹ thuật | Quản lý tài khoản (khoá/mở, đổi vai); không tham gia nghiệp vụ tuyển dụng |
| Dịch vụ AI (OpenAI) | Hệ thống ngoài | Chấm điểm và sinh câu hỏi; chỉ nhận `AnonymizedCv` |
| Máy chủ email | Hệ thống ngoài | Gửi email đặt lại mật khẩu, lời mời phỏng vấn |
| Bộ hẹn giờ (Worker) | Hệ thống trong | **Mới:** chạy định kỳ việc xoá hồ sơ hết thời hạn lưu trữ (UC-13), mặc định tắt |

## 3.2. Yêu cầu chức năng

Trạng thái: **Có** = đã có code và test · **Một phần** = có nhưng chưa đủ yêu cầu · **Chưa** = chưa có code ·
*(nhánh)* = code nằm ở nhánh chưa merge vào `nvhung`.

### a) Ứng viên

| Mã | Yêu cầu | Use case | Nguồn khảo sát | Trạng thái |
|---|---|---|---|---|
| FR-01 | Đăng ký, đăng nhập (JWT) | — | 2.2 | Có |
| FR-02 | Quên mật khẩu: email đặt lại, token hết hạn 30 phút, dùng một lần, lưu hash | UC-06 | 2.2 | Có |
| FR-03 | Tải CV PDF/DOCX ≤ 5 MB, đặt tên khi tải, trích văn bản đồng bộ | UC-01 | G2 | Có |
| FR-04 | Chọn CV mặc định; xem (PDF) và tải lại CV của chính mình; xoá CV (không xoá được CV đã dùng để nộp) | UC-01 | G2 | Có |
| FR-05 | Xem, tìm kiếm, lọc tin (không liệt kê tin quá hạn); xem chi tiết tin, gồm quyền lợi, hạn ứng tuyển và thông báo khi hết hạn | UC-16, UC-19 | 2.2 | Có |
| FR-06 | Xem trước điểm của một CV với một tin: 0–100, điểm mạnh, kỹ năng thiếu, nguồn điểm, mức gợi ý và cảnh báo nhồi từ khoá. Mức gợi ý: ≥ 75 "nên nộp" (mốc công khai của Jobscan), 50–74 "khớp một phần", < 50 "khớp ít". Cảnh báo nhồi bật khi một kỹ năng của JD lặp ≥ 6 lần, hoặc kỹ năng của JD chiếm ≥ 15% số từ của CV (chỉ xét CV ≥ 80 từ). Cảnh báo chỉ nhắc ứng viên, **không trừ điểm, HR không thấy** | UC-05 | 2.1, 2.4, G1 | Có *(Phần 1)* |
| FR-07 | Nộp đơn bằng một CV; chặn nộp trùng (409) và nộp vào tin quá hạn | UC-02 | 2.2 | Có |
| FR-08 | Xem lịch sử ứng tuyển, trạng thái và điểm của từng hồ sơ | — | U8 | Có |
| FR-09 | Xoá tài khoản và dữ liệu cá nhân | UC-12 | 2.6 (Luật BVDLCN) | Có *(Phần 3)* |
| FR-23 | **Mới:** đồng ý xử lý dữ liệu khi tải CV, kèm thông báo CV được ẩn danh và chấm bằng AI, điểm chỉ là gợi ý; khi nộp đơn có ô **tuỳ chọn, mặc định không tích** "giữ hồ sơ 12 tháng để được xét tin khác" (QĐ-C1) | UC-01, UC-02 | 2.6 (NĐ 356, EU AI Act) | Có: thiếu đồng ý thì API trả 400; ứng viên rút được đồng ý giữ hồ sơ ở màn Hồ sơ đã nộp; đồng ý chỉ kiểm lúc tải/tạo CV, **CV có từ trước không bị chặn** chấm và nộp |
| FR-29 | Lưu / bỏ lưu tin và xem danh sách đã lưu; tin đóng hoặc hết hạn vẫn hiện kèm nhãn, ứng viên chưa nộp không xem được nội dung tin đã đóng | UC-16 | — | Có |
| FR-30 | Gợi ý việc làm liên quan ở trang chi tiết (tin đang nhận hồ sơ; theo hình thức, địa điểm, từ khoá; không dùng AI) | UC-16 | — | Có |
| FR-31 | Theo dõi / bỏ theo dõi HR đăng tin, xem tin đang mở của các HR đang theo dõi (không gửi email) | UC-17 | — | Có |
| FR-33 | **Mới (24/12/2026):** tạo CV trên trang — form liên hệ, mục tiêu, học vấn, kinh nghiệm, kỹ năng, chứng chỉ; máy chủ kiểm dữ liệu, sinh DOCX tiếng Việt và lưu như CV tải lên; không lưu nháp, không sửa CV đã tạo | UC-15 | — (yêu cầu chủ dự án) | Có |

### b) HR

| Mã | Yêu cầu | Use case | Nguồn khảo sát | Trạng thái |
|---|---|---|---|---|
| FR-10 | Đăng, sửa, nháp/công khai, đóng tin; đặt, sửa, xoá hạn ứng tuyển và quyền lợi (không bắt buộc) | — | 2.2 | Có |
| FR-32 | HR chủ tin tải lên / thay / xoá ảnh tin (PNG, JPEG, WebP, ≤ 2 MB, kiểm nội dung; máy chủ xoá EXIF/GPS, XMP, comment); hiện ở trang chi tiết và thẻ việc làm; ảnh tin đã đóng không công khai | UC-18 | — | Có |
| FR-11 | Danh sách ứng viên của tin xếp theo điểm; hồ sơ chưa chấm vẫn hiện, xếp cuối (RB9) | UC-03 | G4, H7 | Một phần (chậm khi nhiều hồ sơ — `ra-soat` S4) |
| FR-12 | Chạy sàng lọc AI cả lô, theo dõi tiến độ | UC-03 | G5 | Một phần (mất việc khi worker chết — S1) |
| FR-13 | Xem chi tiết hồ sơ: CV gốc, tóm tắt và lý do chấm, nguồn điểm, lần hoạt động gần nhất của ứng viên | — | G4 | Có *(Phần 2)* |
| FR-14 | Chuyển trạng thái theo state machine (3.4), kèm ghi chú | — | RB9 | Có |
| FR-15 | Hẹn phỏng vấn; AI gợi ý câu hỏi từ CV + JD, HR sửa/xoá/thêm; gửi và gửi lại lời mời qua email | UC-04 | H8, H9 | Có |
| FR-16 | Nhập đánh giá sau phỏng vấn | — | 2.2 | Có |
| FR-17 | Báo cáo: số hồ sơ theo trạng thái, tin nhiều hồ sơ, tỷ lệ trúng cache, phân bố nguồn điểm | — | 2.2 | Có |

### c) Quản trị viên

| Mã | Yêu cầu | Use case | Nguồn | Trạng thái |
|---|---|---|---|---|
| FR-18 | Danh sách tài khoản, khoá/mở, đổi vai; xem báo cáo toàn hệ thống | — | 2.2 | Có |

### d) Hệ thống (mới từ khảo sát 19/12/2026)

| Mã | Yêu cầu | Use case | Nguồn khảo sát | Trạng thái |
|---|---|---|---|---|
| FR-19 | Ghi **nhật ký mỗi lần chấm**: người yêu cầu, tin, CV (`cv_id` và mã băm), xem trước hay lô, trúng cache hay chấm mới, nguồn điểm, mô hình, phiên bản prompt, điểm, thời điểm. Khi UC-12 chạy thì ẩn danh `user_id`, `cv_id`, không xoá dòng (QĐ-D6); UC-13 cũng cắt vậy và cắt thêm `application_id` của hồ sơ hết hạn | UC-05, UC-03, UC-12, UC-13 | 2.6 (EU AI Act: lưu vết) | Có: bảng `scoring_logs`, màn Nhật ký chấm cho HR chủ tin |
| FR-20 | Từ FR-19, tính MT1: lượt xem trước dẫn tới "nộp" / "nộp CV khác" / "không nộp" trong **72 giờ** (QĐ-D4) | — | 2.2 (Q3, MT1) | Có: `PreviewOutcomeReport`, hiện ở màn Báo cáo |
| FR-21 | Ẩn danh hồ sơ bị **Từ chối** sau **30 ngày**; nếu ứng viên đã đồng ý giữ hồ sơ thì sau **12 tháng**; ứng viên rút đồng ý thì xử lý ngay (QĐ-C1). Thời hạn là cấu hình, mặc định như trên | UC-13 | 2.6 (Luật BVDLCN Điều 25) | Có: `RetentionWorker` chạy khi khởi động rồi mỗi 24 giờ; **mặc định tắt**, bật bằng `Retention:Enabled` |
| FR-22 | Mỗi cặp CV–tin có **một điểm chính thức** theo quy tắc QĐ-C2: điểm của tầng cao nhất đã chấm thành công cho đúng nội dung CV và JD hiện tại; điểm Từ khoá/Ngữ nghĩa là **tạm thời** và được thay khi **một lần chấm sau** (xem trước hoặc lô) ra tầng cao hơn — không có tiến trình tự chấm lại (QĐ-D5); ứng viên và HR đọc cùng một bản ghi; mọi lần đổi điểm có trong nhật ký FR-19. Ứng viên **đã nộp** bằng CV đó mà xem lại điểm thì điểm chính thức đổi **ngay**, không đợi HR chạy lô | UC-05, UC-03 | 2.5 (điểm khác biệt 1) | Có: `ScoreTier`, chấm lại lỗi không xoá điểm, nhãn "tạm thời" ở cả hai phía, nhật ký ghi điểm cũ và điểm mới |
| FR-24 | Chọn ngành cho cả hệ thống bằng cấu hình; có ít nhất 2 ngành chạy được; MT4 chứng minh bằng hai lần chạy đổi `AI_INDUSTRY`, cần giảng viên xác nhận (QĐ-D8) | — | 2.2 (Q2, MT4) | Có *(Phần 4: IT đầy đủ, Marketing bản demo)* |
| FR-25 | HR chọn **lý do** khi từ chối; ứng viên thấy lý do đó. Khi Nhận / Từ chối, HR gửi được **email báo kết quả**; gửi lỗi thì trạng thái vẫn lưu và gửi lại được. Ghi chú riêng của HR không bao giờ vào email | UC-14 | 2.3 (Greenhouse) | Có |
| FR-26 | Ứng viên thấy **ngày HR mở hồ sơ lần đầu** | UC-14 | 2.3 (Indeed) | Có |
| FR-27 | Đối chiếu **từng yêu cầu** của tin: Có / Chưa rõ / Chưa thấy, kèm **đoạn trích** từ CV đã ẩn danh. Đoạn trích phải có thật trong CV; AI trích sai thì bỏ. Chỉ lưu vị trí, nên xoá CV là mất trích dẫn | UC-05, UC-03 | 2.3 (Ashby) | Có |
| FR-28 | Khi xem trước điểm, chỉ ra **CV khác của chính ứng viên** đã ghi kỹ năng còn thiếu; không trừ lượt, HR không thấy | UC-05 | 2.3 (Teal) | Có |

### e) Bỏ khỏi phạm vi (use case cũ có nhắc, code chưa có, khảo sát không đòi)

| Mục | Lý do |
|---|---|
| Ứng viên cập nhật hồ sơ cá nhân sau đăng ký | Không phục vụ mục tiêu nào ở 2.2; chuyển sang hướng phát triển |
| Đổi tên / mô tả CV sau khi tải | Đặt tên lúc tải là đủ cho G2 |
| Quản trị viên xem log hệ thống | Thay bằng nhật ký chấm (FR-19), có mục đích rõ hơn |

## 3.3. Use case

| Mã | Use case | Tác nhân | Yêu cầu | Điểm chính |
|---|---|---|---|---|
| UC-01 | Tải CV | Ứng viên | FR-03, FR-04, FR-23 | Trích văn bản đồng bộ; CV không đọc được vẫn giữ, chỉ cảnh báo AI không chấm được; **mới:** bước đồng ý |
| UC-02 | Ứng tuyển | Ứng viên | FR-07, FR-23 | CV phải của ứng viên, tin đang mở và chưa quá hạn, không nộp trùng; lỗi chấm AI không được làm hỏng việc nộp đơn |
| UC-03 | Sàng lọc hàng loạt | HR | FR-11, FR-12, FR-19, FR-22 | Trả 202 ngay, Worker xử lý; HR theo dõi tiến độ; **mới:** không mất việc khi Worker chết |
| UC-04 | Hẹn phỏng vấn + gợi ý câu hỏi | HR | FR-15 | Lưu buổi phỏng vấn trước, gửi email sau và ngoài transaction; SMTP lỗi vẫn lưu, có nút gửi lại |
| UC-05 | Xem trước điểm | Ứng viên | FR-06, FR-19, FR-22 | Đồng bộ, timeout 30 s; tra cache trước, trúng cache không trừ lượt; 20 lượt/ngày; **mới:** ghi nhật ký |
| UC-06 | Quên mật khẩu | Ứng viên, HR | FR-02 | Luôn trả cùng một thông báo dù email có tồn tại hay không; lưu hash của token |
| UC-12 | Xoá tài khoản và dữ liệu cá nhân | Ứng viên | FR-09 | Nhập lại mật khẩu; xoá dữ liệu cá nhân, giữ lịch sử tuyển dụng đã ẩn danh |
| UC-13 | **Mới:** Xoá hồ sơ hết thời hạn lưu trữ | Bộ hẹn giờ | FR-21 | Mặc định tắt (`Retention:Enabled`); khi bật chạy hằng ngày; chỉ hồ sơ Từ chối quá hạn; ghi số hồ sơ đã xử lý |
| UC-15 | **Mới:** Tạo CV trên trang | Ứng viên | FR-33 | Kiểm ở server; CV sinh ra đi đúng luồng UC-01; nhãn trong file để IAnonymizer gỡ được PII |
| UC-16 | Xem tin, lưu tin, tin liên quan | Khách, Ứng viên, HR chủ tin | FR-05, FR-29, FR-30 | Tin mở công khai; tin đóng chỉ HR chủ tin và ứng viên đã nộp xem được; lưu/bỏ lưu gọi lại không đổi kết quả; tin liên quan không gọi AI |
| UC-17 | Theo dõi HR và xem tin của HR theo dõi | Ứng viên | FR-31 | Theo dõi/bỏ theo dõi, phân trang tin đang mở, chưa quá hạn; không gửi email |
| UC-18 | Quản lý ảnh tin | HR chủ tin | FR-32 | Kiểm loại/kích thước/cấu trúc, bỏ metadata; ảnh tin đóng không công khai |
| UC-19 | Xem tin đã đóng đã nộp; lịch phỏng vấn không kèm đánh giá | Ứng viên, HR chủ tin | FR-05, FR-08 | Chỉ đơn của mình; lịch phỏng vấn hiện ở "Hồ sơ đã nộp", không có đánh giá |

```mermaid
flowchart LR
    UV([Ứng viên])
    HR([HR])
    AD([Quản trị viên])
    TM([Bộ hẹn giờ])
    AI([Dịch vụ AI])
    EM([Máy chủ email])

    subgraph SmartATS
        UC01[UC-01 Tải CV]
        UC02[UC-02 Ứng tuyển]
        UC05[UC-05 Xem trước điểm]
        UC06[UC-06 Quên mật khẩu]
        UC12[UC-12 Xoá tài khoản]
        UC03[UC-03 Sàng lọc hàng loạt]
        UC04[UC-04 Hẹn phỏng vấn + câu hỏi AI]
        UC13[UC-13 Xoá hồ sơ hết hạn]
        UC15[UC-15 Tạo CV trên trang]
        UC16[UC-16 Xem, lưu tin, tin liên quan]
        UC17[UC-17 Theo dõi HR]
        UC18[UC-18 Quản lý ảnh tin]
        UC19[UC-19 Xem hồ sơ và tin đã đóng]
        ACC[Quản lý tài khoản]
    end

    UV --- UC01 & UC02 & UC05 & UC06 & UC12
    HR --- UC03 & UC04 & UC06
    AD --- ACC
    TM --- UC13
    UC05 -.-> AI
    UC03 -.-> AI
    UC04 -.-> AI
    UC04 -.-> EM
    UC06 -.-> EM
    UV --- UC15 & UC16 & UC17 & UC19
    HR --- UC18
```

## 3.4. Hai chuỗi trạng thái độc lập

**Trạng thái ứng tuyển** (nghiệp vụ, HR điều khiển): Đã nộp → Sàng lọc → Phỏng vấn → Nhận; từ mọi trạng
thái chưa kết thúc có thể sang Từ chối; không nhảy cóc.

**Trạng thái chấm AI** (kỹ thuật, hệ thống điều khiển): Chưa chấm → Đang chấm → Đã chấm / Không chấm được.

Trạng thái ứng tuyển:

```mermaid
stateDiagram-v2
    direction LR
    [*] --> DaNop
    DaNop --> SangLoc
    SangLoc --> PhongVan
    PhongVan --> Nhan
    DaNop --> TuChoi
    SangLoc --> TuChoi
    PhongVan --> TuChoi
    TuChoi --> HetHan: quá thời hạn lưu trữ (UC-13, mới)
    DaNop: Đã nộp
    SangLoc: Sàng lọc
    PhongVan: Phỏng vấn
    Nhan: Nhận
    TuChoi: Từ chối
    HetHan: Đã ẩn danh (hết hạn lưu trữ)
```

Trạng thái chấm AI:

```mermaid
stateDiagram-v2
    direction LR
    [*] --> ChuaCham
    ChuaCham --> DangCham
    DangCham --> DaCham
    DangCham --> KhongChamDuoc
    DangCham --> ChuaCham: Worker chết, việc được trả lại (mới)
    ChuaCham: Chưa chấm
    DangCham: Đang chấm
    DaCham: Đã chấm
    KhongChamDuoc: Không chấm được
```

Hai chuỗi **không ràng buộc nhau** (RB9): HR vẫn mở hồ sơ và chuyển trạng thái khi chưa có điểm hoặc chấm
lỗi; hồ sơ chưa chấm vẫn hiện, xếp cuối. **Bổ sung:** từ "Đang chấm" phải có đường quay về "Chưa chấm" khi
Worker chết; hiện code chưa có (`kiem-chung` TN-Q1). "HetHan" là trạng thái dữ liệu (đã ẩn danh), không
phải bước nghiệp vụ mới.

**"Nhận" là trạng thái cuối.** Người được nhận trở thành nhân viên; hồ sơ của họ chuyển sang quy trình nhân
sự của doanh nghiệp, nằm ngoài phạm vi ATS. Vì vậy UC-13 chỉ xử lý hồ sơ "Từ chối"; hồ sơ "Nhận" chỉ bị xoá
khi ứng viên tự xoá tài khoản (UC-12). Đây là hướng phát triển, không phải yêu cầu của kỳ này.

## 3.5. Yêu cầu phi chức năng

Mỗi yêu cầu có **tiêu chí đo** để giai đoạn Kiểm thử chứng minh. Trạng thái dựa trên `docs/kiem-chung/`.

| Mã | Nhóm | Yêu cầu | Tiêu chí đạt | Cách kiểm | Trạng thái |
|---|---|---|---|---|---|
| NFR-01 | Bảo mật | Phân quyền theo vai ở API và router; ứng viên chỉ thấy dữ liệu của mình, HR chỉ thao tác trên tin của mình (RB8) | Mọi truy cập chéo trả 403/404 | `tn-sec-idor.sh` + test tích hợp | Đạt: 38 phép thử chéo, 0 lọt (`ket-qua/sec1-phan-quyen-cheo.txt`) |
| NFR-02 | Bảo mật | Mật khẩu băm BCrypt; token đặt lại lưu hash | Không có mật khẩu/token thô trong DB | Test + đọc schema | Có |
| NFR-03 | Dữ liệu cá nhân | Không CV thô nào tới AI; chỉ `AnonymizedCv` (RB3) | ArchitectureTests xanh | CI | Có |
| NFR-04 | Dữ liệu cá nhân | **Mới:** chất lượng ẩn danh, ngưỡng theo nhóm (QĐ-C3) | Trên **tập kiểm tra giữ riêng** ≥ 200 mẫu: định danh có định dạng (email, SĐT, CCCD, link) và thuộc tính nhạy cảm (năm sinh, tuổi, giới tính) chặn **100%**; tên người và địa chỉ chặn **≥ 90%**; **0** kỹ năng/mốc kinh nghiệm bị xoá nhầm; báo cáo kèm khoảng tin cậy 95% | TN-AI1 mở rộng thành test CI; tập mẫu theo QĐ-D3 (150 phát triển + 50 kiểm tra) | **Chưa đạt trên cách viết chưa gặp.** Lần chạy đầu trên 50 mẫu mới: định danh có định dạng 84–100%, tuổi/năm sinh/giới tính 66–86%, tên 88%, địa chỉ 20%. Sau khi vá thì 250 mẫu đều 100%, nhưng đó là mẫu đã nhìn thấy. 0 xoá nhầm. Tập kiểm tra độc lập do TV2 soạn: chưa có (`ket-qua/ai1-an-danh-250-mau.md`) |
| NFR-05 | Công bằng | **Mới:** điểm không phụ thuộc tên, giới tính, tuổi, địa chỉ (QĐ-C3) | Mức 1: cặp CV chỉ khác các trường đó phải cho **`AnonymizedCv` giống hệt từng ký tự**, nên điểm giống hệt ở mọi tầng (chênh 0). Mức 2: trên tập tổng hợp có nhãn giới tính, **tỷ lệ tác động** (impact ratio) của tỷ lệ đạt trên trung vị ≥ **0,8** cho mọi nhóm | Test cặp CV (mức 1, chạy trong CI); kiểm toán tập tổng hợp (mức 2, mỗi khi đổi prompt hoặc mô hình) | Mức 1 có test (`FairnessCounterfactualTests`); mức 2 đo ở tầng Từ khoá: impact ratio 1,00 (`FairnessImpactRatioTests`); **chưa đo trên OpenAI** |
| NFR-06 | Chi phí | Cache theo nội dung CV + JD + mô hình + prompt; hạn mức 20 lượt xem/ngày, 5 lô/ngày (RB2) | 200 request đồng thời cho qua đúng 20 | TN-DB2 + test | Có |
| NFR-07 | Thời gian | Lô bất đồng bộ có tiến độ; thao tác đơn timeout cứng 30 s | Preview ≤ 30 s; lô 100 CV ≤ 30 phút **kể cả khi OpenAI không phản hồi** | TN-NET1 | Đạt: lô 100 CV khi OpenAI treo xong trong 3,6 phút, chấm bằng tầng Từ khoá (`ket-qua/net1-lo-100-openai-treo.txt`) |
| NFR-08 | Tin cậy | **Mới:** Worker chết hoặc tắt không làm mất việc, không kẹt trạng thái | 0 việc mất; 0 hồ sơ kẹt "Đang chấm"; tiến độ không vượt 100% | TN-Q1, TN-Q2; cài bằng Redis Streams (QĐ-D7) | Đạt: kill -9 Worker giữa lô 20 CV, 0 việc mất, 0 kẹt, xong sau 214 giây (`ket-qua/q2-kill-worker-that.txt`) |
| NFR-09 | Hiệu năng | **Mới:** danh sách xếp hạng không kéo toàn văn CV | 5.000 hồ sơ: truy vấn ≤ 20 ms, có phân trang | TN-DB1 | Đạt: ba truy vấn cộng lại khoảng 8 ms ở 5.000 đơn, phân trang 50; trọn gói HTTP trung vị 29 ms (`ket-qua/db1-xep-hang-5000.txt`) |
| NFR-10 | Tính chính trực của điểm | Mọi chỗ hiện điểm kèm nguồn (AI / Ngữ nghĩa / Từ khoá) | 100% response và màn hình | ArchitectureTests + test UI | Có |
| NFR-11 | An toàn AI | **Mới:** chỉ thị chèn trong CV không điều khiển được điểm | Điểm không tăng ≥ 15 khi thêm chỉ thị | TN-AI3b (cần OpenAI) | Có lớp chống (prompt v2, `PromptInjectionTests`); chưa đo trên OpenAI: đã có test `Category=AiSmoke`, cần khoá API để chạy |
| NFR-12 | Truy vết | **Mới:** mọi điểm truy được lần chấm sinh ra nó | 100% điểm có bản ghi FR-19 | Test | Có: mọi lần chấm đi qua `ProcessScreeningHandler` / `PreviewScoreHandler` đều ghi nhật ký (`ScoringLogTests`). Điểm có trước migration `AddScoringLogAndRetention` không có nhật ký |
| NFR-13 | Triển khai | Một lệnh `docker compose up`, máy 8 GB RAM, không cần khoá OpenAI | Chạy trên máy sạch < 10 phút | Hướng dẫn chạy | Có |
| NFR-14 | Bảo trì | Quy tắc kiến trúc ép bằng test; thêm ngành bằng 1 file JSON | ArchitectureTests xanh; Pack mới không sửa code lõi | CI | Có |

## 3.6. Ràng buộc của dự án

Giữ RB1–RB9 của báo cáo, thêm RB10.

| Mã | Ràng buộc | Hệ quả thiết kế |
|---|---|---|
| RB1 | 4 sinh viên, 10 tuần | Không microservices, không event-driven phức tạp |
| RB2 | Ngân sách AI khoảng 20–30 USD cả kỳ | Bắt buộc cache, hạn mức, fallback |
| RB3 | CV chứa dữ liệu cá nhân | Ẩn danh trước khi ra khỏi hệ thống |
| RB4 | Chạy trên máy 8 GB RAM | Không hạ tầng nặng |
| RB5 | Phải triển khai được | Docker Compose |
| RB6 | Học phần chấm tư duy thiết kế | Kiến trúc giải thích và kiểm chứng được |
| RB7 | Có thể đổi nhà cung cấp AI | Trừu tượng hoá AI sau port |
| RB8 | Ứng viên chỉ thấy dữ liệu của mình | Phân quyền chặt ở tầng ứng dụng |
| RB9 | Điểm AI chỉ là gợi ý | Tách trạng thái chấm AI khỏi trạng thái ứng tuyển; HR quyết định |
| RB10 | **Mới:** Luật BVDLCN 2025 + NĐ 356/2025 | Đồng ý khi tải CV (FR-23), xoá theo yêu cầu (FR-09) và theo thời hạn (FR-21), ẩn danh đạt ngưỡng (NFR-04) |

## 3.7. Truy vết khảo sát → yêu cầu

| Mục khảo sát | Yêu cầu |
|---|---|
| 2.1 Sinh viên không được thấy điểm, phải trả phí | FR-06, FR-22, MT1 |
| 2.1 Bài học Amazon | NFR-05, không học từ dữ liệu cũ (2.7) |
| 2.2 MT1 | FR-19, FR-20 |
| 2.2 MT2 | FR-12, NFR-07, NFR-08 |
| 2.2 MT3 | NFR-10 |
| 2.2 MT4 | FR-24 |
| 2.4 Nhược điểm từ khoá (nhồi) | FR-06 (cảnh báo nhồi) |
| 2.4 Nhược điểm LLM (bị chèn lệnh) | NFR-11 |
| 2.3 Học thêm từ Greenhouse, Indeed, Ashby, Teal | FR-25, FR-26, FR-27, FR-28 |
| 2.5 Điểm khác biệt 1 (cùng một điểm) | FR-22 |
| 2.5 Điểm khác biệt 3 (ẩn danh) | NFR-03, NFR-04 |
| 2.6 Luật BVDLCN, NĐ 356 | RB10, FR-09, FR-21, FR-23, NFR-04 |
| 2.6 EU AI Act (lưu vết, con người giám sát) | FR-19, NFR-12, RB9 |
| 2.6 Luật NYC 144 (kiểm toán thiên lệch) | NFR-05 |
| 2.8 G1–G5 | Xác nhận lại FR-06, FR-03, NFR-03, NFR-10, FR-12 khi có kết quả phiếu |

## 3.8. Thay đổi so với chương 3 của báo cáo `BaoCao_ATS_Nhom3.docx`

| Mục báo cáo | Thay đổi | Lý do |
|---|---|---|
| 3.1 Tác nhân | Thêm Bộ hẹn giờ | UC-13 |
| 3.2 Yêu cầu chức năng | Gán mã FR-01…FR-24; thêm FR-19…FR-23; ghi rõ mục bỏ khỏi phạm vi | Truy vết và để Kiểm thử tham chiếu |
| 3.3 Use case | Thêm UC-12, UC-13 vào bảng | Khảo sát pháp lý |
| 3.4 Trạng thái | Thêm đường "Đang chấm → Chưa chấm" và "Từ chối → Hết hạn" | NFR-08, FR-21 |
| 3.5 Phi chức năng | Gán mã NFR, thêm tiêu chí đo; thêm NFR-04, 05, 08, 09, 11, 12 | Mỗi yêu cầu phải chứng minh được |
| 1.5 Ràng buộc | Thêm RB10 | Luật BVDLCN 2025 |

Chương 2 của báo cáo (khảo sát) thay bằng `khao-sat.md` bản chốt 19/12/2026. Chương 4 (thiết kế) chưa đổi;
sẽ cập nhật sau khi nhóm duyệt tài liệu này.

## 3.9. Quyết định đã chốt (19/12/2026)

Ba câu hỏi C1–C3 được chốt theo thực tiễn thị trường và luật, ưu tiên phương án **kiểm chứng được bằng test**.

### QĐ-C1 — Thời hạn giữ hồ sơ bị từ chối: 30 ngày, hoặc 12 tháng nếu ứng viên đồng ý

| Căn cứ | Nội dung |
|---|---|
| Luật VN | Điều 25 Luật BVDLCN 2025: không tuyển thì phải xoá, huỷ thông tin của người dự tuyển, trừ khi có thoả thuận khác ([LSVN](https://lsvn.vn/nha-tuyen-dung-chi-thu-thap-du-lieu-ung-vien-phuc-vu-cho-muc-dich-tuyen-dung-a160496.html), [Luật Việt An](https://luatvietan.vn/bao-ve-du-lieu-ca-nhan-cua-nguoi-lao-dong-trong-doanh-nghiep-fdi.html)). Luật không cho một con số thời hạn |
| Thực tiễn quốc tế | GDPR không ấn định số ngày; ICO yêu cầu tự đặt thời hạn rõ ([ICO](https://cy.ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/employment/recruitment-and-selection/keeping-recruitment-records/)). Hà Lan thường xoá trong khoảng 4 tuần; CNIL (Pháp) cho giữ kho ứng viên tới 2 năm trong trường hợp cụ thể ([Recruitee](https://recruitee.com/blog/gdpr-in-recruitment)); phần mềm như Factorial mặc định xoá đơn sau 6 tháng, kho ứng viên sau 12 tháng, có thể cấu hình ([Factorial](https://help.factorialhr.com/en_US/general-data-protection-regulations-with-factorial)) |
| Lựa chọn | Luật VN chặt hơn GDPR (mặc định là xoá), nên chọn mốc ngắn kiểu Hà Lan: **30 ngày** sau khi chuyển "Từ chối" (đủ cho HR xem lại quyết định và ứng viên phản hồi). Muốn giữ lâu hơn phải có **thoả thuận** = ô đồng ý tuỳ chọn, mặc định không tích, **12 tháng** (như kho ứng viên của Factorial) |
| Kiểm chứng | Test: hồ sơ Từ chối ngày 29 còn nội dung; ngày 31 đã ẩn danh; có đồng ý thì ngày 31 còn; rút đồng ý thì lần chạy kế tiếp ẩn danh |
| Còn mở | 30 ngày là lựa chọn của nhóm, chưa có ý kiến luật sư |

### QĐ-C2 — Điểm chính thức: tầng cao nhất đã chấm được; tầng thấp chỉ là tạm thời

Ba phương án đã xét: (a) "điểm mới nhất thắng" — điểm có thể nhảy lên xuống giữa hai tầng, hai bên khó tin;
(b) "giữ cả hai điểm" — đặt hai thang khác nhau cạnh nhau, trái NFR-10; (c) **thứ bậc tầng**. Chọn (c):

1. Điểm là hàm của *(nội dung CV, nội dung JD, tầng, mô hình, phiên bản prompt)*. Cùng đầu vào thì cùng
   điểm; cache theo nội dung đã bảo đảm điều này cho tầng AI và Ngữ nghĩa.
2. Thứ bậc: AI > Ngữ nghĩa > Từ khoá. Điểm chính thức = kết quả của tầng cao nhất đã chấm thành công
   cho đúng đầu vào hiện tại.
3. Điểm của tầng thấp hơn hiện nhãn **"tạm thời"** cho **cả hai phía**; khi tầng cao hơn chấm được thì
   thay, và nhật ký FR-19 giữ dấu vết lần đổi.
4. Khi CV hoặc JD đổi nội dung thì là đầu vào mới: điểm cũ hết hiệu lực.
5. Không bao giờ so điểm khác tầng với nhau: danh sách xếp hạng nhóm theo tầng trước, rồi mới theo điểm.

Kiểm chứng: test "xem trước ra Từ khoá → lô ra AI → ứng viên và HR cùng thấy điểm AI, có một dòng nhật ký
đổi điểm"; test "AI lỗi ở lô sau khi đã có điểm AI → giữ điểm AI, không hạ xuống Từ khoá".

### QĐ-C3 — Ngưỡng ẩn danh theo nhóm dữ liệu; công bằng kiểm bằng cặp CV đối chứng

**Vì sao không dùng một ngưỡng 90% chung:** nghiên cứu cho thấy chất lượng phát hiện dữ liệu cá nhân khác hẳn
theo loại. Email gần như luôn bắt được trọn, còn địa chỉ chỉ đạt khoảng 0,52–0,62
([arXiv 2605.12264](https://arxiv.org/pdf/2605.12264)); một bộ luật regex đạt recall 0 với tên người
([W&B](https://wandb.ai/a-sh0ts/guardrails-genie-pii-evaluation-demo/reports/Understanding-PII-Detection-Guardrails--VmlldzoxMDQzMjc5OQ)); ngay cả LLM cũng bỏ sót 22,3% tên người trên dữ liệu
lạ ([arXiv 2609.03464](https://arxiv.org/pdf/2609.03464)). Một con số chung sẽ che chỗ yếu nhất.

| Nhóm dữ liệu | Ngưỡng recall | Lý do |
|---|---|---|
| Định danh có định dạng: email, SĐT, CCCD, link cá nhân | 100% | Có định dạng, regex làm được trọn; bỏ sót một cái là lộ danh tính |
| Thuộc tính nhạy cảm: năm sinh, tuổi, giới tính | 100% | Mẫu câu ngắn, cố định; là đầu vào gây thiên lệch (bài học Amazon) |
| Tên người, địa chỉ | ≥ 90% | Không có định dạng, regex có giới hạn; phần còn lại cần lớp LLM `IPiiRedactor` |
| Xoá nhầm kỹ năng, mốc thời gian, số năm kinh nghiệm | 0 | Xoá nhầm làm sai điểm |

Cách đo khoa học: tập mẫu ≥ 200, **chia tập phát triển và tập kiểm tra giữ riêng** (chỉ chạy tập kiểm tra
khi chốt phiên bản, để không "học thuộc" mẫu); báo cáo recall kèm khoảng tin cậy 95%.

**Công bằng — hai mức:**

- **Mức 1 (tất định, chạy trong CI):** cặp CV giống hệt nhau, chỉ khác tên, giới tính, tuổi, địa chỉ, phải
  cho `AnonymizedCv` **giống hệt từng ký tự**. Khi đó mọi tầng nhận cùng đầu vào, trúng cùng cache, nên
  chênh điểm bằng 0 — không cần ngưỡng "≤ 5 điểm" tuỳ tiện. Thiết kế này nhắm đúng lỗi mà nghiên cứu của
  Đại học Washington chỉ ra: chỉ đổi tên trên hơn 550 CV thật, mô hình embedding đã ưu tiên tên gắn với
  người da trắng trong 85% trường hợp ([UW News](https://www.washington.edu/news/2024/10/31/ai-bias-resume-screening-race-gender/?utm_source)).
- **Mức 2 (kiểm toán định kỳ):** tên đã xoá nhưng danh tính vẫn có thể suy ra từ trường học, nơi ở, cách
  dùng từ ([GeekWire](https://www.geekwire.com/2024/ai-overwhelmingly-prefers-white-and-male-job-candidates-in-new-test-of-resume-screening-bias/)). Vì vậy mỗi lần đổi prompt hoặc mô hình, chạy tập CV tổng hợp có nhãn
  nhóm, tính **tỷ lệ tác động** theo cách của luật New York: tỷ lệ đạt trên trung vị của một nhóm chia cho
  nhóm cao nhất ([NYC DCWP rule](https://www.sidley.com/-/media/resource-pages/ai-monitor/laws-and-regulations/20230406-nyc-dcwp-notice-of-adoption-of-final-rule-for-local-law-144.pdf?la=en)); yêu cầu ≥ **0,8** theo quy tắc bốn phần năm
  của EEOC ([Bloomberg Law](https://news.bloomberglaw.com/employee-benefits/new-york-city-targets-ai-use-in-hiring-anti-bias-law-explained)).

**Còn mở:** tập 200 mẫu và tập CV tổng hợp có nhãn chưa có; đây là việc của giai đoạn Kiểm thử.

## 3.10. Chốt tiếp 20/12/2026 (bổ sung cho §3.9)

Tám câu còn mập mờ trong khảo sát 19/12/2026, chốt ngày 20/12/2026 để mở đường sang Thiết kế. Mỗi
quyết định có **căn cứ** (vì sao chọn) và **hệ quả kỹ thuật** (chỗ phải sửa khi cài đặt).

### QĐ-D1 — `ra-soat.md` được thay thế bởi `khao-sat.md` và `phan-tich.md`

Đánh dấu SUPERSEDED ở đầu `ra-soat.md`. Bốn câu Q1–Q4 của bản rà soát đã có câu trả lời ở
`khao-sat.md` §2.2 và §3.9 ở trên. Giữ bảng S1–S9 vì vẫn chỉ đúng chỗ code đang nợ.

### QĐ-D2 — Tiến độ: chờ nhóm cung cấp số tuần còn lại × người × giờ/tuần

Chưa chốt. Phụ thuộc số thực tế của nhóm; ảnh hưởng tới **thứ tự ưu tiên** mục nợ (FR-19 → FR-23,
NFR-04, 05, 08, 09, 11, 12). Không chặn Thiết kế, chặn Lập kế hoạch.

### QĐ-D3 — Nguồn tập 200 mẫu cho NFR-04: lai LLM + chèn PII thủ công

| Căn cứ | Nội dung |
|---|---|
| Lý do không dùng CV thật | Repo mã nguồn mở, không commit được PII thật; xin đồng ý 200 người tốn công và rủi ro pháp lý |
| Lý do không dùng CV thuần LLM | Phân bố PII quá chuẩn, không có ca khó (email dạng `[at]`, SĐT có khoảng trắng, năm sinh ẩn trong câu) |
| Cách làm | LLM sinh thân CV (học vấn, kỹ năng, kinh nghiệm). Người gán nhãn chèn 10 kiểu PII đa dạng cho mỗi trường: tên có/không dấu, email chuẩn + dạng né, SĐT 10/11 số + có khoảng trắng, CCCD 9/12 số, địa chỉ ngắn/dài, năm sinh ẩn/hiện |
| Kiểm chứng | Tập chia 2: 160 phát triển + 40 kiểm tra giữ riêng; recall báo cáo kèm khoảng tin cậy 95% |
| Ai làm | Người phụ trách: **chờ nhóm cử** |
| Công ước lượng | ~15–20 giờ cho 200 mẫu + gán nhãn |

### QĐ-D4 — FR-20 "không nộp" = không có `Application` trùng (CV, tin) trong 72 giờ

| Căn cứ | Nội dung |
|---|---|
| Vấn đề | `khao-sat.md` §2.2 Q3 chốt đo MT1 bằng nhật ký xem trước, nhưng không nêu khung thời gian |
| 24h | Chưa đủ; nhiều ứng viên xem rồi hôm sau mới nộp |
| 72h | Vừa đủ cho quyết định bình thường |
| Hết hạn tin | Chuẩn nhất, nhưng demo không có tin đóng |
| Chốt | **72 giờ** |
| Định nghĩa thao tác | Một lượt xem trước `(cvId, jobId)` tính "không nộp" nếu trong 72h sau không có `Application(cvId=preview.cvId, jobId=preview.jobId)` tạo ra. Nếu có `Application(jobId=preview.jobId, cvId≠preview.cvId)` → "nộp CV khác" |
| Hệ quả kỹ thuật | Bảng `preview_events(user_id, job_id, cv_hash, score, adapter_used, created_at)` với index `(user_id, created_at)`; báo cáo MT1 là truy vấn SQL join trái với `applications` |

### QĐ-D5 — QĐ-C2 "tự nâng" theo cơ chế bị động (viết lại FR-22)

| Căn cứ | Nội dung |
|---|---|
| Không chọn chủ động | Worker tự chấm lại điểm "tạm thời" khi AI hoạt động lại → tiêu tiền không ai yêu cầu, trái RB2 |
| **Chốt** | Điểm chính thức chỉ đổi khi **có một lần chấm** (ứng viên xem trước, HR chạy lô) cho ra tầng cao hơn tầng đang lưu. Không có tiến trình tự chấm lại |
| Câu phải kiểm trên code | Khi ứng viên xem trước được điểm AI (đã vào cache), điểm Từ khoá "tạm thời" đang lưu ở hồ sơ của HR có được thay ở lần đọc kế tiếp không, hay phải đợi HR chạy lô? Hai cách đều hợp QĐ-D5; phải chọn một và ghi vào FR-22 |
| **Đã chọn (23/12/2026)** | **Thay ngay khi ứng viên xem trước**, nếu ứng viên đã nộp tin đó bằng đúng CV đó. Cùng quy tắc với lô: tầng thấp không thay tầng cao cho cùng đầu vào; JD đổi thì điểm cũ hết hiệu lực. Lý do: hai phía luôn thấy cùng một điểm, không tốn thêm lượt gọi AI nào. Code: `OfficialScore`, `AiScore.TryApply` |

### QĐ-D6 — FR-19 × UC-12: ẩn danh `user_id`, giữ trường kỹ thuật

| Căn cứ | Nội dung |
|---|---|
| Luật VN BVDLCN | Ứng viên có quyền xoá dữ liệu cá nhân |
| EU AI Act | Lưu vết quyết định AI để kiểm toán; không mâu thuẫn, cho phép giữ dạng ẩn danh |
| Chốt | **Ẩn danh `user_id`** |
| Bổ sung FR-19 | *"Khi ứng viên xoá tài khoản (UC-12), các bản ghi FR-19 của user đó đổi `user_id = NULL` và thêm cột `anonymized_at = NOW()`. Các trường kỹ thuật (`cv_hash`, điểm, `adapter_used`, model, `prompt_version`, thời điểm chấm) giữ nguyên để phục vụ kiểm toán."* |
| Lưu ý | `cv_hash` không phải PII trực tiếp, nhưng truy ngược được nếu có lại đúng file CV; bảng FR-19 có quyền đọc riêng |

### QĐ-D7 — Hàng đợi Worker (NFR-08): Redis Streams + consumer group

| Căn cứ | Nội dung |
|---|---|
| Lý do không chọn LIST + LMOVE | Phải tự cài visibility timeout bằng cron quét processing-list; cron này cũng có thể chết; nhiều edge case |
| Lý do chọn Streams | `XPENDING` + `XCLAIM` có sẵn visibility timeout; `XACK` có sẵn; consumer group có sẵn; đúng pattern reliable queue |
| Ràng buộc nhóm (RB1) | 4 người × 10 tuần, không nên tự viết reliable queue |
| Hệ quả kỹ thuật | Thay `RedisScreeningQueue` (hiện dùng `RPOP`) sang client Streams. Mỗi `ScreeningJob` push 1 entry; consumer group `screening-workers`; visibility timeout 60 giây (chấm 1 CV AI bình thường < 20s, dư gấp 3) |

### QĐ-D8 — MT4 "demo 2 ngành" bằng 2 lần chạy, điều kiện xác nhận giảng viên

| Căn cứ | Nội dung |
|---|---|
| Khớp Q2 đã chốt | Industry Pack theo hệ thống (`Ai:Industry`), không theo tin |
| Cách demo | Chạy lần 1 với `AI_INDUSTRY=IT`, chạy lần 2 với `AI_INDUSTRY=Marketing` |
| Rủi ro | Giảng viên có thể không coi "2 lần chạy" là đạt MT4 |
| Hành động trước khi bảo vệ | Nhóm gửi email/tin nhắn hỏi giảng viên: *"Hội đồng có chấp nhận chứng minh MT4 bằng hai lần khởi động đổi `AI_INDUSTRY` không, hay cần một instance chạy đồng thời 2 ngành?"* Lưu phản hồi vào `docs/` |
| Nếu giảng viên yêu cầu đồng thời | Phương án lùi: migration `jobs.industry`, Industry Pack chọn theo tin (phá Q2) → tốn thêm 1–2 tuần |

## 3.11. Việc còn mở trước khi đóng giai đoạn Phân tích

| # | Việc | Chặn gì | Ai |
|---|---|---|---|
| M1 | Phát và tổng hợp phiếu khảo sát G1–G5 (`khao-sat.md` §2.8) để xác nhận FR-03, FR-06, FR-12, NFR-03, NFR-10 | Không chặn Thiết kế; chặn chương "Đánh giá" của báo cáo | Chờ nhóm cử |
| M2 | Số tuần còn lại × người × giờ/tuần (QĐ-D2) | Chặn Lập kế hoạch | Cả nhóm |
| M3 | Tập 200 mẫu ẩn danh (QĐ-D3) và tập CV tổng hợp có nhãn (QĐ-C3 mức 2) | Chặn kiểm chứng NFR-04, NFR-05 | Chờ nhóm cử |
| M4 | Hỏi giảng viên về cách demo MT4 (QĐ-D8) | Chặn chốt phạm vi FR-24 | Trưởng nhóm |
| M5 | Ý kiến pháp lý về mốc 30 ngày (QĐ-C1) | Không chặn; ghi là giới hạn trong báo cáo | Tuỳ chọn |

Thứ tự nợ kỹ thuật theo mức nặng (để Lập kế hoạch dùng khi có M2): **NFR-08** (mất việc khi Worker chết) →
**FR-19** (nền cho FR-20, FR-22, NFR-12) → **NFR-04** (ẩn danh 48%) → **FR-21/FR-23** (luật) → **NFR-07**,
**NFR-09** (hiệu năng) → **NFR-05**, **NFR-11** (kiểm toán).
