# Chương 3 — Phân tích yêu cầu

> Bản 19/12/2026 · Nhóm 3 · Gốc: `khao-sat.md` (chốt 19/12/2026). Giữ cấu trúc 3.1–3.5 và mã RB1–RB9 của
> báo cáo `BaoCao_ATS_Nhom3.docx` để đồng bộ; bổ sung mã yêu cầu (FR, NFR), RB10, truy vết về khảo sát và
> trạng thái so với code hiện tại. Đặc tả từng use case: `use-cases.md`.
>
> Cột **Trạng thái** chỉ là đánh giá hiện trạng, **chưa phải quyết định giữ code**. Quyết định Giữ / Sửa
> nằm ở `ra-soat.md`, và chỉ chốt sau khi nhóm duyệt tài liệu này.

## 3.1. Tác nhân

| Tác nhân | Loại | Mô tả |
|---|---|---|
| Ứng viên | Nghiệp vụ | Đăng ký, quản lý nhiều CV, xem trước điểm, tự ứng tuyển, xoá dữ liệu của mình |
| HR | Nghiệp vụ | Đăng tin, sàng lọc, xếp hạng, phỏng vấn, đánh giá, chuyển trạng thái |
| Quản trị viên | Kỹ thuật | Quản lý tài khoản (khoá/mở, đổi vai); không tham gia nghiệp vụ tuyển dụng |
| Dịch vụ AI (OpenAI) | Hệ thống ngoài | Chấm điểm và sinh câu hỏi; chỉ nhận `AnonymizedCv` |
| Máy chủ email | Hệ thống ngoài | Gửi email đặt lại mật khẩu, lời mời phỏng vấn |
| Bộ hẹn giờ (Worker) | Hệ thống trong | **Mới:** chạy định kỳ việc xoá hồ sơ hết thời hạn lưu trữ (UC-13) |

## 3.2. Yêu cầu chức năng

Trạng thái: **Có** = đã có code và test · **Một phần** = có nhưng chưa đủ yêu cầu · **Chưa** = chưa có code ·
*(nhánh)* = code nằm ở nhánh chưa merge vào `nvhung`.

### a) Ứng viên

| Mã | Yêu cầu | Use case | Nguồn khảo sát | Trạng thái |
|---|---|---|---|---|
| FR-01 | Đăng ký, đăng nhập (JWT) | — | 2.2 | Có |
| FR-02 | Quên mật khẩu: email đặt lại, token hết hạn 30 phút, dùng một lần, lưu hash | UC-06 | 2.2 | Có |
| FR-03 | Tải CV PDF/DOCX ≤ 5 MB, đặt tên khi tải, trích văn bản đồng bộ | UC-01 | G2 | Có |
| FR-04 | Chọn CV mặc định; xoá CV (không xoá được CV đã dùng để nộp) | UC-01 | G2 | Có |
| FR-05 | Xem, tìm kiếm, lọc tin; xem chi tiết tin | — | 2.2 | Có |
| FR-06 | Xem trước điểm của một CV với một tin: 0–100, điểm mạnh, kỹ năng thiếu, nguồn điểm, mức gợi ý và cảnh báo nhồi từ khoá | UC-05 | 2.1, G1 | Có *(Phần 1)* |
| FR-07 | Nộp đơn bằng một CV; chặn nộp trùng (409) | UC-02 | 2.2 | Có |
| FR-08 | Xem lịch sử ứng tuyển, trạng thái và điểm của từng hồ sơ | — | U8 | Có |
| FR-09 | Xoá tài khoản và dữ liệu cá nhân | UC-12 | 2.6 (Luật BVDLCN) | Có *(Phần 3)* |
| FR-23 | **Mới:** đồng ý xử lý dữ liệu khi tải CV, kèm thông báo CV được ẩn danh và chấm bằng AI, điểm chỉ là gợi ý | UC-01 | 2.6 (NĐ 356, EU AI Act) | Chưa |

### b) HR

| Mã | Yêu cầu | Use case | Nguồn khảo sát | Trạng thái |
|---|---|---|---|---|
| FR-10 | Đăng, sửa, nháp/công khai, đóng tin | — | 2.2 | Có |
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
| FR-19 | Ghi **nhật ký mỗi lần chấm**: người yêu cầu, tin, mã băm CV, xem trước hay lô, nguồn điểm, mô hình, phiên bản prompt, điểm, thời điểm | UC-05, UC-03 | 2.6 (EU AI Act: lưu vết) | Chưa (chỉ có dòng log console) |
| FR-20 | Từ FR-19, tính MT1: lượt xem trước dẫn tới "không nộp" / "nộp CV khác" / "nộp" | — | 2.2 (Q3, MT1) | Chưa |
| FR-21 | Xoá/ẩn danh hồ sơ bị **Từ chối** quá thời hạn lưu trữ cấu hình được | UC-13 | 2.6 (Luật BVDLCN) | Chưa |
| FR-22 | Mỗi cặp CV–tin có **một điểm chính thức**; ứng viên và HR thấy cùng điểm đó và cùng nguồn | UC-05, UC-03 | 2.5 (điểm khác biệt 1) | Một phần (điểm Từ khoá không vào cache nên hai phía có thể thấy hai điểm) |
| FR-24 | Chọn ngành cho cả hệ thống bằng cấu hình; có ít nhất 2 ngành chạy được | — | 2.2 (Q2, MT4) | Có *(Phần 4: IT đầy đủ, Marketing bản demo)* |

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
| UC-02 | Ứng tuyển | Ứng viên | FR-07 | CV phải của ứng viên, tin đang mở, không nộp trùng; lỗi chấm AI không được làm hỏng việc nộp đơn |
| UC-03 | Sàng lọc hàng loạt | HR | FR-11, FR-12, FR-19, FR-22 | Trả 202 ngay, Worker xử lý; HR theo dõi tiến độ; **mới:** không mất việc khi Worker chết |
| UC-04 | Hẹn phỏng vấn + gợi ý câu hỏi | HR | FR-15 | Lưu buổi phỏng vấn trước, gửi email sau và ngoài transaction; SMTP lỗi vẫn lưu, có nút gửi lại |
| UC-05 | Xem trước điểm | Ứng viên | FR-06, FR-19, FR-22 | Đồng bộ, timeout 30 s; tra cache trước, trúng cache không trừ lượt; 20 lượt/ngày; **mới:** ghi nhật ký |
| UC-06 | Quên mật khẩu | Ứng viên, HR | FR-02 | Luôn trả cùng một thông báo dù email có tồn tại hay không; lưu hash của token |
| UC-12 | Xoá tài khoản và dữ liệu cá nhân | Ứng viên | FR-09 | Nhập lại mật khẩu; xoá dữ liệu cá nhân, giữ lịch sử tuyển dụng đã ẩn danh |
| UC-13 | **Mới:** Xoá hồ sơ hết thời hạn lưu trữ | Bộ hẹn giờ | FR-21 | Chạy hằng ngày; chỉ hồ sơ Từ chối quá hạn; ghi số hồ sơ đã xử lý |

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

## 3.5. Yêu cầu phi chức năng

Mỗi yêu cầu có **tiêu chí đo** để giai đoạn Kiểm thử chứng minh. Trạng thái dựa trên `docs/kiem-chung/`.

| Mã | Nhóm | Yêu cầu | Tiêu chí đạt | Cách kiểm | Trạng thái |
|---|---|---|---|---|---|
| NFR-01 | Bảo mật | Phân quyền theo vai ở API và router; ứng viên chỉ thấy dữ liệu của mình, HR chỉ thao tác trên tin của mình (RB8) | Mọi truy cập chéo trả 403/404 | `tn-sec-idor.sh` + test tích hợp | Chưa chạy kiểm chứng |
| NFR-02 | Bảo mật | Mật khẩu băm BCrypt; token đặt lại lưu hash | Không có mật khẩu/token thô trong DB | Test + đọc schema | Có |
| NFR-03 | Dữ liệu cá nhân | Không CV thô nào tới AI; chỉ `AnonymizedCv` (RB3) | ArchitectureTests xanh | CI | Có |
| NFR-04 | Dữ liệu cá nhân | **Mới:** chất lượng ẩn danh | Chặn ≥ 90% bộ mẫu dữ liệu cá nhân tiếng Việt, không xoá nhầm kỹ năng | TN-AI1 thành test CI | Chưa đạt (48%) |
| NFR-05 | Công bằng | **Mới:** điểm không phụ thuộc tên, giới tính, tuổi | Cặp CV chỉ khác các trường đó: chênh 0 điểm ở tầng Từ khoá, ≤ 5 điểm ở tầng AI | Test cặp CV | Chưa có test |
| NFR-06 | Chi phí | Cache theo nội dung CV + JD + mô hình + prompt; hạn mức 20 lượt xem/ngày, 5 lô/ngày (RB2) | 200 request đồng thời cho qua đúng 20 | TN-DB2 + test | Có |
| NFR-07 | Thời gian | Lô bất đồng bộ có tiến độ; thao tác đơn timeout cứng 30 s | Preview ≤ 30 s; lô 100 CV ≤ 30 phút **kể cả khi OpenAI không phản hồi** | TN-NET1 | Chưa đạt (~50 phút) |
| NFR-08 | Tin cậy | **Mới:** Worker chết hoặc tắt không làm mất việc, không kẹt trạng thái | 0 việc mất; 0 hồ sơ kẹt "Đang chấm"; tiến độ không vượt 100% | TN-Q1, TN-Q2 | Chưa đạt |
| NFR-09 | Hiệu năng | **Mới:** danh sách xếp hạng không kéo toàn văn CV | 5.000 hồ sơ: truy vấn ≤ 20 ms, có phân trang | TN-DB1 | Chưa đạt (86 ms, 39 MB) |
| NFR-10 | Tính chính trực của điểm | Mọi chỗ hiện điểm kèm nguồn (AI / Ngữ nghĩa / Từ khoá) | 100% response và màn hình | ArchitectureTests + test UI | Có |
| NFR-11 | An toàn AI | **Mới:** chỉ thị chèn trong CV không điều khiển được điểm | Điểm không tăng ≥ 15 khi thêm chỉ thị | TN-AI3b (cần OpenAI) | Chưa kiểm |
| NFR-12 | Truy vết | **Mới:** mọi điểm truy được lần chấm sinh ra nó | 100% điểm có bản ghi FR-19 | Test | Chưa |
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

## 3.9. Câu hỏi nhóm cần chốt trước khi sang thiết kế

| # | Câu hỏi | Ảnh hưởng |
|---|---|---|
| C1 | Thời hạn lưu trữ hồ sơ bị Từ chối là bao lâu (ví dụ 90, 180 hay 365 ngày)? | FR-21, UC-13 |
| C2 | Điểm chính thức khi preview ra Từ khoá nhưng lô sau ra AI: lấy điểm mới nhất, hay điểm tầng cao nhất, hay giữ cả hai có nhãn? | FR-22 |
| C3 | Ngưỡng NFR-04 (90%) và NFR-05 (≤ 5 điểm) có phù hợp không? | Kiểm thử |
