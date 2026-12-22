# Khảo sát chức năng — từ mục tiêu đến quyết định cho từng chức năng

> Bản nháp 22/12/2026 · Nhóm 3 · Bổ sung cho `khao-sat.md` (chương 2). File đó trả lời *vì sao* làm
> SmartATS. File này trả lời *làm những chức năng nào*, và với từng chức năng: các sản phẩm đã khảo sát
> làm gì, SmartATS **làm theo**, **tham khảo**, **làm khác** hay **không làm**, vì sao, và chức năng đó
> thành yêu cầu nào ở `phan-tich.md`.

## 1. Phương pháp

Đi theo một chuỗi. Mỗi bước chỉ dùng kết quả của bước trước, nên bất kỳ chức năng nào cũng truy ngược được
về vấn đề ban đầu.

```mermaid
flowchart LR
    A[Vấn đề<br/>§2] --> B[Mục đích<br/>§2]
    B --> C[Mục tiêu đo được<br/>MT1–MT6, §2]
    C --> D[Cây chức năng<br/>CN1–CN9, §3]
    D --> E[Ma trận chức năng × 8 sản phẩm<br/>§4]
    E --> F[Quyết định<br/>Theo / Tham khảo / Khác / Bỏ]
    F --> G[Yêu cầu FR/NFR<br/>phan-tich.md]
```

**Bốn loại quyết định.** Mỗi chức năng con nhận đúng một loại.

| Quyết định | Nghĩa | Khi nào chọn |
|---|---|---|
| **Theo** | Làm giống cách phổ biến của các sản phẩm đã có | Chức năng nền, ai cũng làm như nhau, người dùng đã quen |
| **Tham khảo** | Lấy ý tưởng của một sản phẩm cụ thể, thu nhỏ hoặc chỉnh cho phạm vi đồ án | Có sản phẩm làm tốt, nhưng làm đủ thì quá sức hoặc ngoài phạm vi |
| **Khác** | Làm theo cách chưa sản phẩm nào công bố; đây là điểm khác biệt phải chứng minh khi kiểm thử | Khảo sát cho thấy khoảng trống (`khao-sat.md` §2.5) |
| **Bỏ** | Không làm, ghi lý do | Ngoài phạm vi (`khao-sat.md` §2.2 "Không làm") hoặc không phục vụ mục tiêu nào |

**Ký hiệu trong ma trận.**

| Ký hiệu | Nghĩa |
|---|---|
| ● | Có, nguồn mô tả rõ |
| ◐ | Có một phần, có điều kiện (trả phí, gói cao cấp), hoặc các nguồn mâu thuẫn |
| ○ | Nguồn cho thấy không có |
| ? | Chưa tìm được nguồn; **không** được hiểu là "không có" |
| — | Không áp dụng (ví dụ Textkernel là API, không có giao diện ứng viên) |

Mã sản phẩm: **JS** Jobscan · **VNW** VietnamWorks · **TCV** TopCV · **ITV** ITviec · **WK** Workable ·
**LI** LinkedIn Hiring Assistant · **TK** Textkernel · **OC** OpenCATS.

**Mức tin cậy của nguồn.** Ghi cạnh mã nguồn `[S…]` ở §6.

- **[N]** là trang của chính nhà cung cấp. Đó là lời họ tự mô tả, chưa phải kiểm chứng độc lập.
- **[B]** là bên thứ ba: bài review hoặc trang tổng hợp.
- Ô không có mã nguồn là *nhận định của nhóm*.

**Giới hạn.** Tra cứu ngày 22/12/2026 qua công cụ tìm kiếm. Trước khi đưa vào báo cáo, mỗi ô ● ◐ phải được
một thành viên mở link, tìm đúng câu mô tả và ghi vào cột "Đã đối chiếu" ở §7.

## 2. Vấn đề → mục đích → mục tiêu

**Vấn đề** (`khao-sat.md` §2.1). Đối chiếu CV với JD tạo ra hai lãng phí đối xứng:

- Ứng viên gửi nhiều CV mà không biết mình thiếu gì.
- HR nhận nhiều CV mà không có cách xếp hạng có giải thích.

Công cụ có sẵn chỉ giải một phía, hoặc thu phí, hoặc không công bố cách chấm. Dữ liệu cá nhân thì đi thẳng
vào mô hình AI.

**Mục đích.** Xây một hệ quản lý tuyển dụng mã nguồn mở. Trong đó **một điểm phù hợp CV–JD duy nhất, có
giải thích và có nguồn**, phục vụ cả ứng viên trước khi nộp lẫn HR khi sàng lọc. Hệ thống phải tuân thủ
luật bảo vệ dữ liệu cá nhân, và người luôn là bên ra quyết định cuối.

**Mục tiêu đo được.** MT1–MT4 đã chốt ở `khao-sat.md` §2.2. MT5 và MT6 là đề xuất ở đây. Hai điểm khác biệt
này đã có ở §2.5 và có NFR đo, nhưng chưa có mục tiêu tương ứng. Duyệt thì ghi bổ sung vào `khao-sat.md`.

| Mã | Mục tiêu | Chỉ số | Trạng thái |
|---|---|---|---|
| MT1 | Ứng viên nhận phản hồi trước khi nộp | Tỷ lệ xem trước dẫn tới "không nộp" / "nộp CV khác" (FR-20) | Đã chốt |
| MT2 | HR sàng lọc nhanh | Lô 100 CV < 30 phút (NFR-07) | Đã chốt |
| MT3 | Điểm minh bạch | 100% điểm có nguồn + điểm mạnh + điểm thiếu (NFR-10) | Đã chốt |
| MT4 | Đa ngành | Demo 2 ngành bằng đổi `AI_INDUSTRY` (FR-24) | Đã chốt |
| MT5 | Dữ liệu cá nhân được bảo vệ | 0 CV thô tới AI; ngưỡng ẩn danh QĐ-C3 đạt; hồ sơ từ chối được ẩn danh đúng hạn (NFR-03, NFR-04, FR-21) | **Đề xuất** |
| MT6 | Luôn có điểm dù AI lỗi | Ngắt OpenAI vẫn có điểm trong ngân sách thời gian (NFR-07) | **Đề xuất** |

## 3. Cây chức năng

Mỗi nhóm chức năng (CN) phục vụ ít nhất một mục tiêu. Nhóm nào không phục vụ mục tiêu nào thì chỉ là
chức năng nền, để hệ thống chạy được.

```mermaid
mindmap
  root((SmartATS))
    CN1 Tài khoản
      Đăng ký, đăng nhập
      Quên mật khẩu
      Quản trị tài khoản
    CN2 Hồ sơ CV
      Tải, lưu nhiều CV
      Trích văn bản
      CV mặc định, xoá
    CN3 Tin tuyển dụng
      Đăng, sửa, đóng
      Tìm, lọc tin
    CN4 Chấm điểm phù hợp
      Xem trước cho ứng viên
      Chấm lô cho HR
      Giải thích + nguồn
      Dự phòng 3 tầng
      Hạn mức + cache
      Ngành theo cấu hình
    CN5 Ứng tuyển
      Nộp đơn, chặn trùng
      Theo dõi trạng thái
    CN6 Quy trình HR
      Danh sách xếp hạng
      Chi tiết hồ sơ
      Chuyển trạng thái
    CN7 Phỏng vấn
      Hẹn lịch, email mời
      Câu hỏi gợi ý AI
      Đánh giá sau PV
    CN8 Riêng tư, tuân thủ
      Đồng ý
      Ẩn danh trước AI
      Tự xoá tài khoản
      Ẩn danh theo thời hạn
      Nhật ký chấm
      Kiểm thử công bằng
    CN9 Báo cáo
```

| Nhóm | Phục vụ mục tiêu | Ghi chú |
|---|---|---|
| CN1 Tài khoản | — | Nền |
| CN2 Hồ sơ CV | MT1 | Nhiều CV là điều kiện để đo "nộp CV khác" (G2) |
| CN3 Tin tuyển dụng | — | Nền |
| CN4 Chấm điểm phù hợp | MT1, MT2, MT3, MT4, MT6 | **Lõi** của sản phẩm |
| CN5 Ứng tuyển | MT1 | Đơn nộp là kết quả MT1 đo |
| CN6 Quy trình HR | MT2, MT3 | |
| CN7 Phỏng vấn | MT2 | |
| CN8 Riêng tư, tuân thủ | MT5 | Bắt buộc theo luật (`khao-sat.md` §2.6) |
| CN9 Báo cáo | MT1, MT2 | Nơi hiện chỉ số |

## 4. Ma trận chức năng × sản phẩm và quyết định

Mỗi nhóm có hai bảng. Bảng **ma trận** cho biết 8 sản phẩm làm gì. Bảng **quyết định** cho biết SmartATS
chọn gì, học từ ai, lấy gì, bỏ gì, và vì sao.

### CN1 — Tài khoản

Mọi sản phẩm có giao diện đều có đăng ký, đăng nhập, đặt lại mật khẩu; không khảo sát sâu.

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Đăng ký, đăng nhập email + mật khẩu | Theo | Chuẩn chung | Bỏ đăng nhập mạng xã hội | Ngoài phạm vi §2.2 | FR-01 |
| Quên mật khẩu | Theo | Chuẩn chung (OWASP) | Một thông báo chung dù email có tồn tại; token băm, 30 phút, dùng một lần | Chống dò tài khoản | FR-02, UC-06 |
| Quản trị tài khoản, đổi vai | Theo | OC (phân quyền người dùng) | Ba vai cố định | Đủ cho đồ án | FR-18 |

### CN2 — Hồ sơ CV (phía ứng viên)

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Tạo CV từ mẫu | ● [S2] | ? | ● ~70 mẫu [S5] | ? | ○ | ○ | — | ○ |
| Lưu nhiều CV trong tài khoản | ◐ tải lên từng lần quét | ? | ● [S5] | ● trang quản lý CV [S9] | ○ nộp theo từng tin | — | — | ○ |
| Trích văn bản / phân tích CV | ● so kỹ năng [S1] | ? | ? | ● [S7] | ● [S11] | ● [S18] | ● sản phẩm lõi [S19] | ◐ nguồn mâu thuẫn [S21][S22] |

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Tạo CV từ mẫu | **Bỏ** | — | — | Ngoài phạm vi §2.2; TopCV, Jobscan đã làm tốt | — |
| Lưu nhiều CV, đặt tên, chọn mặc định | Tham khảo | TCV, ITV | Danh sách CV có tên; một CV mặc định; không xoá được CV đã dùng để nộp | G2: ứng viên giữ nhiều bản; MT1 cần đo "nộp CV khác" | FR-03, FR-04 |
| Trích văn bản | Tham khảo | TK | Chỉ trích văn bản thô PDF/DOCX + nhận kỹ năng bằng `SkillCatalog`; **bỏ** trích hồ sơ có cấu trúc đầy đủ (chức danh, học vấn, địa điểm) | Textkernel cần danh mục lớn và công duy trì (`khao-sat.md` §2.4, kỹ thuật 2) | FR-03 |

### CN3 — Tin tuyển dụng

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Đăng, sửa, đóng tin | ○ | ● | ● | ● | ● [S10] | ● | — | ● job order [S21] |
| Đăng một lần ra nhiều cổng | ○ | ○ | ○ | ○ | ● 200+ cổng [S15] | ○ | — | ? |
| Ứng viên tìm, lọc tin | ○ | ● | ● | ● | ◐ trang tuyển dụng từng công ty | ● | — | ? |

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Đăng, sửa, nháp/công khai, đóng | Theo | OC, WK | Vòng đời tin: Nháp → Công khai → Đóng | Chuẩn chung | FR-10 |
| Đăng ra nhiều cổng | **Bỏ** | WK | — | "Kết nối cổng tuyển dụng ngoài" ngoài phạm vi §2.2 | — |
| Tìm, lọc tin | Theo | ITV, TCV | Tìm theo từ khoá, lọc cơ bản | Chuẩn chung; không phải chợ việc làm công cộng | FR-05 |

### CN4 — Chấm điểm phù hợp CV–JD (lõi)

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Ứng viên xem điểm trước khi nộp | ● Match Rate, miễn phí có giới hạn [S1] | ● [S3][B] | ◐ trả phí [S4] | ○ chỉ NTD [S7] | ○ | ○ | — | ○ |
| HR thấy điểm, xếp hạng | ○ | ? | ◐ bộ lọc CV [S6][B] | ● điểm + 3 lý do, gói cao cấp, trừ fresher [S7] | ● xếp theo mức phù hợp [S12] | ● [S17] | ● 0–100 + điểm con [S19] | ○ |
| Cùng một điểm cho cả hai phía | ○ | ○ | ○ | ○ | ○ | ○ | — | ○ |
| Giải thích: điểm mạnh, điểm thiếu | ◐ chỉ từ khoá thiếu [S1] | ◐ gợi ý sửa [S3] | ○ không công bố [S4] | ● 3 lý do [S7] | ● tóm tắt [S12] | ● tiêu chí có/thiếu [S16] | ◐ điểm con | — |
| Ghi rõ nguồn điểm (AI hay từ khoá) | ○ | ? | ○ | ○ không nêu mô hình [S7] | ? | ◐ trang minh bạch AI [S16] | — | — |
| Vẫn có điểm khi dịch vụ AI lỗi | ? | ? | ? | ? | ? | ? | ? | — |
| Hạn mức dùng AI | ● miễn phí có giới hạn [S1] | ? | ● theo lượt trả phí [S4] | ● theo gói tin [S7] | ● credit; công cụ miễn phí 3/ngày khách, 30/ngày + 100/tháng có tài khoản [S14] | ● gói Recruiter [S17] | ● hợp đồng | — |
| Theo ngành | ? | ? | ? | ● chỉ IT | ◐ câu hỏi PV theo ngành [S14] | ? | ● danh mục đa ngành [S19] | — |

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Ứng viên xem trước điểm | Tham khảo + **Khác** | JS | Lấy: thang 0–100, danh sách kỹ năng thiếu, mức gợi ý. **Khác:** miễn phí trong hạn mức, và điểm đó chính là điểm HR thấy | G1; fresher không có công cụ (`khao-sat.md` §2.1) | FR-06, UC-05 |
| HR xem danh sách xếp hạng, chấm cả lô | Tham khảo | ITV, WK | Lấy: điểm + lý do cạnh từng hồ sơ, xếp theo điểm. **Bỏ** giới hạn gói và "không cho fresher". Chấm lô chạy nền vì 100–300 CV không chờ được trong một request | G4, G5 | FR-11, FR-12, UC-03 |
| Cùng một điểm cho cả hai phía | **Khác** | — | Một bản ghi điểm chính thức cho mỗi cặp CV–tin; điểm tầng thấp là tạm thời (QĐ-C2) | 0/8 sản phẩm làm; điểm khác biệt số 1 | FR-22 |
| Giải thích | Tham khảo | LI, ITV | Lấy cấu trúc "có / thiếu" của LinkedIn và số lý do ngắn của ITviec: `strengths` + `gaps` + tóm tắt | G4: HR chỉ tin khi thấy lý do | FR-06, FR-13 |
| Ghi nguồn điểm | **Khác** | — | Nhãn AI / Ngữ nghĩa / Từ khoá cạnh **mọi** điểm, kèm nhãn "tạm thời" | Ba thang khác nhau dễ bị so nhầm; luật đòi minh bạch | NFR-10 |
| Dự phòng 3 tầng | **Khác** | Kỹ thuật của JS (từ khoá), TK (ngữ nghĩa), LI (LLM) | Ghép 3 kỹ thuật thành chuỗi OpenAI → Embedding → Từ khoá | Không sản phẩm nào công bố cách xử lý khi AI lỗi | NFR-07, MT6 |
| Cảnh báo nhồi từ khoá | **Khác** | — | Cảnh báo khi tầng Từ khoá cho điểm cao bất thường | Nhược điểm đã biết của kỹ thuật 1 (`khao-sat.md` §2.4) | FR-06 |
| Hạn mức + cache | Tham khảo | WK, JS | Lấy: hạn mức theo ngày (20 lượt xem trước, 5 lô). **Khác:** trúng cache không trừ lượt | Giữ chi phí OpenAI cho đồ án | NFR-06, RB2 |
| Ngành theo cấu hình | Tham khảo | TK | Lấy ý tưởng danh mục kỹ năng theo ngành, thu nhỏ thành 1 file JSON mỗi ngành (Industry Pack) | MT4; doanh nghiệp nhỏ tự thêm ngành | FR-24, NFR-14 |
| Học từ dữ liệu tuyển cũ | **Bỏ** | Bài học Amazon | — | Sao chép thiên lệch (`khao-sat.md` §2.4, kỹ thuật 5) | — |

### CN5 — Ứng tuyển

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Nộp đơn bằng CV đã lưu | ○ | ● | ● "Ứng tuyển ngay" [S5] | ● | ● | ● | — | ? |
| Ứng viên theo dõi trạng thái | ◐ bảng kanban **tự nhập** [S2] | ? | ? không tìm được nguồn | ? | ? | — | — | ○ |

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Nộp đơn, chặn trùng | Theo | Cổng việc làm | Nộp bằng một CV đã lưu; nộp trùng trả 409; lỗi chấm AI không làm hỏng việc nộp | Chuẩn chung | FR-07, UC-02 |
| Theo dõi trạng thái | Tham khảo + **Khác** | JS | Lấy cách hiện danh sách đơn kèm trạng thái của Jobscan. **Khác:** trạng thái do HR cập nhật, ứng viên không phải tự nhập | U8 đo xem ứng viên có biết hồ sơ đang ở đâu không | FR-08 |

### CN6 — Quy trình HR

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Danh sách ứng viên theo tin (pipeline) | — | ? | ◐ [S6][B] | ◐ theo dõi trạng thái từng CV [S7] | ● pipeline tuỳ biến [S10] | ● pipeline theo dự án [S17] | — | ● pipeline theo job order [S21] |
| Ghi chú, lịch sử liên hệ | — | ? | ? | ◐ chia sẻ trong nhóm [S7] | ? | ● thẻ, ghi chú [S17] | — | ● [S21] |
| Người quyết định cuối | — | ? | ? | ? | ? | ● "không ra quyết định tự động" [S16] | — | ● không có AI |

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Danh sách xếp hạng theo tin | Theo | OC | Lấy pipeline theo tin của OpenCATS. **Bỏ** pipeline tuỳ biến của Workable: dùng một state machine cố định. Hồ sơ chưa chấm vẫn hiện, xếp cuối | H7; phạm vi 10 tuần | FR-11, RB9 |
| Chi tiết hồ sơ | Theo | OC | CV gốc, tóm tắt, lý do, nguồn điểm, lần hoạt động gần nhất | G4 | FR-13 |
| Chuyển trạng thái + ghi chú | Theo | OC, LI | Mỗi lần chuyển có ghi chú; chỉ đi theo các cạnh hợp lệ | Chuẩn chung | FR-14 |
| Người quyết định cuối | Theo | LI | AI không bao giờ tự đổi trạng thái | EU AI Act: con người giám sát | FR-14 |

### CN7 — Phỏng vấn

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Hẹn lịch, gửi lời mời | — | ? | ? | ? | ● ứng viên tự chọn giờ, đồng bộ lịch [S10] | ◐ điều phối phỏng vấn [S17] | — | ◐ lịch tích hợp [S23][B] |
| Câu hỏi phỏng vấn do AI gợi ý | — | ? | ? | ? | ● theo chức danh + ngành; có nguồn nói theo JD + hồ sơ ứng viên [S14][S12] | ◐ câu hỏi sơ tuyển [S17] | — | ○ |
| Phiếu đánh giá sau phỏng vấn | — | ? | ? | ? | ● scorecard, bộ câu hỏi mẫu [S10] | ? | — | ? |

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Hẹn lịch, email mời | Tham khảo | OC | Lấy: HR chọn giờ, hệ thống gửi email, có nút gửi lại. **Bỏ** ứng viên tự chọn giờ và đồng bộ Google/Microsoft của Workable | Phạm vi; không kết nối hệ thống ngoài | FR-15, UC-04 |
| Câu hỏi gợi ý AI | Tham khảo + **Khác** | WK | Lấy: bộ câu hỏi theo vị trí. **Khác:** sinh từ **CV đã ẩn danh + JD** của đúng ứng viên đó; HR sửa, xoá, thêm | H8, H9 | FR-15 |
| Đánh giá sau phỏng vấn | Tham khảo | WK | Lấy dạng đơn giản: điểm + nhận xét. **Bỏ** thư viện 300+ mẫu | Phạm vi | FR-16 |

### CN8 — Riêng tư và tuân thủ

| Chức năng con | JS | VNW | TCV | ITV | WK | LI | TK | OC |
|---|---|---|---|---|---|---|---|---|
| Xin đồng ý xử lý dữ liệu | ? | ? | ? | ? | ◐ công tắc tuỳ chọn [S13] | ? | — | ? |
| Ẩn danh CV | ? | ? | ? | ? | ● ẩn tên, địa chỉ với **HR** ở vòng đầu [S11] | ? | ● đánh dấu PII, khách tự xoá [S20] | ? |
| Ẩn liên hệ tới khi ứng viên đồng ý | — | ? | ? | ● lời mời công việc, mở liên hệ khi ứng viên đồng ý [S8] | ? | ? | — | ? |
| Tự xoá dữ liệu theo thời hạn | — | ? | ? | ? | ● bật trong Settings > Compliance; mỗi đơn tính riêng; loại trừ hồ sơ còn hoạt động; xoá không khôi phục [S13] | ? | — | ? |
| Ứng viên tự xoá tài khoản | ? | ? | ? | ? | ? | ? | — | ? |
| Nhật ký mỗi lần AI chấm | ? | ? | ? | ? | ? | ◐ có trang minh bạch AI [S16] | — | — |
| Kiểm thử công bằng công khai | ? | ? | ? | ? | ? | ? | ? | — |

Bảng này có nhiều dấu ? nhất. Các sản phẩm thương mại ít công bố cách họ tuân thủ. Đây là khoảng trống
SmartATS lấp bằng cách công bố cả cách làm lẫn kết quả kiểm thử.

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Xin đồng ý | Tham khảo + **Khác** | WK | Workable để tuỳ chọn. SmartATS **bắt buộc** khi tải CV và thông báo rõ CV được ẩn danh, chấm bằng AI | NĐ 356; minh bạch theo EU AI Act | FR-23 |
| Ẩn danh trước AI | Tham khảo + **Khác** | WK, TK | Lấy danh sách trường cần ẩn của Workable và cách đánh dấu PII của Textkernel. **Khác:** ẩn trước **AI** chứ không chỉ trước HR; ép ở mức kiểu `AnonymizedCv`; có ngưỡng chất lượng trong CI | Luật BVDLCN; bài học Amazon | NFR-03, NFR-04 |
| Ẩn liên hệ tới khi đồng ý | **Bỏ** (giữ ý) | ITV | Không làm, vì SmartATS không có chức năng HR tìm ứng viên chưa nộp đơn. Ý tưởng "ứng viên chủ động cho phép" được dùng ở ô "giữ hồ sơ 12 tháng" | Ứng viên đã nộp đơn tức là đã chọn chia sẻ với tin đó | FR-23, QĐ-C1 |
| Ẩn danh theo thời hạn | Tham khảo + **Khác** | WK | Lấy: thời hạn là cấu hình; tính theo từng đơn; job chạy tự động. **Khác:** *ẩn danh* thay vì xoá, để giữ thống kê MT1/MT2; chỉ áp dụng hồ sơ Từ chối | Luật BVDLCN Điều 25 | FR-21, UC-13, QĐ-C1 |
| Tự xoá tài khoản | Theo | Yêu cầu của luật | Nhập lại mật khẩu; xoá dữ liệu cá nhân, giữ lịch sử đã ẩn danh | Luật BVDLCN | FR-09, UC-12 |
| Nhật ký chấm | **Khác** | — | Ghi mọi lần chấm: ai, tin, CV (băm), tầng, mô hình, prompt, điểm, thời điểm | EU AI Act: lưu vết | FR-19, NFR-12 |
| Kiểm thử công bằng | **Khác** | — | Cặp CV đối chứng phải ra `AnonymizedCv` giống hệt; impact ratio ≥ 0,8 | NYC LL144 | NFR-05 |

### CN9 — Báo cáo

| Chức năng con | Quyết định | Học từ | Lấy gì / bỏ gì | Vì sao | Yêu cầu |
|---|---|---|---|---|---|
| Thống kê hồ sơ theo trạng thái, tin nhiều hồ sơ | Theo | OC, WK | Bảng số liệu cơ bản | Chuẩn chung | FR-17 |
| Tỷ lệ trúng cache, phân bố nguồn điểm | **Khác** | — | Cho thấy bao nhiêu điểm là AI, bao nhiêu là tạm thời | MT3, MT6 | FR-17 |
| Chỉ số MT1 | **Khác** | — | Tính từ nhật ký FR-19 | MT1 | FR-20 |

## 5. Tổng hợp

### 5.1. Đếm quyết định

| Quyết định | Số chức năng con | Ở đâu |
|---|---|---|
| Theo | 12 | CN1, CN3, CN5, CN6, CN9; tự xoá tài khoản |
| Tham khảo (kể cả 6 ô Tham khảo + Khác) | 14 | Nhiều nhất ở CN4, CN7, CN8 |
| Khác (thuần) | 8 | Cùng điểm, nguồn điểm, dự phòng, nhồi từ khoá, nhật ký, công bằng, 2 chỉ số báo cáo |
| Bỏ | 4 | Tạo CV, đăng nhiều cổng, học dữ liệu cũ, ẩn liên hệ |
| **Tổng** | **38** | |

Các chức năng **Khác** tập trung ở CN4 và CN8. Đó cũng là nơi `khao-sat.md` §2.5 đặt điểm khác biệt.
Kiểm thử phải chứng minh đúng các ô này. Chức năng **Theo** không cần chứng minh tính mới, chỉ cần chạy đúng.

### 5.2. Truy vết hai chiều

**Chiều 1, chức năng → yêu cầu.** Mọi chức năng con không bị Bỏ đều có ít nhất một mã FR/NFR (cột "Yêu
cầu" ở §4).

**Chiều 2, yêu cầu → chức năng.** Mọi FR ở `phan-tich.md` §3.2 đều xuất hiện ít nhất một lần ở §4:

| FR | Nhóm | FR | Nhóm | FR | Nhóm |
|---|---|---|---|---|---|
| FR-01, 02, 18 | CN1 | FR-10, 05 | CN3 | FR-15, 16 | CN7 |
| FR-03, 04 | CN2 | FR-06, 11, 12, 22, 24 | CN4 | FR-09, 19, 21, 23 | CN8 |
| FR-07, 08 | CN5 | FR-13, 14 | CN6 | FR-17, 20 | CN9 |

### 5.3. Câu hỏi mở phát hiện khi khảo sát chức năng

| Mã | Câu hỏi | Từ đâu | Đề xuất |
|---|---|---|---|
| CN-Q1 | Ứng viên được **báo** khi trạng thái đổi không, hay chỉ tự vào xem? | ITviec báo qua email + SMS + trung tâm thông báo [S7][S8]; phiếu U9 | Chờ kết quả U9. Nếu đa số chọn email thì thêm FR báo email khi trạng thái đổi. Zalo/SMS thì Bỏ |
| CN-Q2 | Có ẩn tên, địa chỉ với **HR** ở vòng sàng lọc đầu như Workable không? | Workable [S11] | Không thêm vào phạm vi. Ghi là hướng phát triển: `AnonymizedCv` đã có, chỉ cần màn hình HR dùng nó |
| CN-Q3 | FR-21 có loại trừ hồ sơ "còn hoạt động" như Workable không? | Workable [S13] | Không cần. FR-21 chỉ áp dụng hồ sơ đã Từ chối, vốn không còn hoạt động trong tin đó |
| CN-Q4 | Mỗi đơn tính thời hạn riêng hay theo ứng viên? | Workable tính riêng từng đơn [S13] | Tính riêng từng đơn: ứng viên bị từ chối ở tin A vẫn giữ đơn đang chờ ở tin B |
| CN-Q5 | MT5, MT6 có được thêm vào `khao-sat.md` §2.2 không? | §2 file này | Đề xuất thêm; nhóm duyệt |

## 6. Nguồn

Tra cứu 22/12/2026. Các mã [S…] được dùng trong ma trận ở §4.

| Mã | Sản phẩm | Nguồn | Loại |
|---|---|---|---|
| S1 | Jobscan | [Match Rate](https://www.jobscan.co/resume-score) · [Tutorial](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) | N |
| S2 | Jobscan | [Jobscan tutorial — job tracker, LinkedIn, cover letter, resume builder](https://www.jobscan.co/jobscan-tutorial) · [FAQ](https://www.jobscan.co/faq) | N |
| S3 | VietnamWorks | [Cake — công cụ AI chấm CV](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) | B |
| S4 | TopCV | [Điều kiện giao dịch chung](https://www.topcv.vn/dieu-kien-giao-dich-chung) | N |
| S5 | TopCV | [Cách tạo CV online](https://www.topcv.vn/cach-tao-cv-online-tren-topcv) · [Ứng dụng TopCV](https://www.topcv.vn/ung-dung-topcv-app-tao-cv-xin-viec) | N |
| S6 | TopCV | [MISA AMIS — Tìm hiểu trang tuyển dụng TopCV](https://amis.misa.vn/86359/tim-hieu-trang-tuyen-dung-top-cv/) | B |
| S7 | ITviec | [AI Match — giới thiệu](https://itviec.com/blog/ai-match-gioi-thieu/) · [AI Match (EN)](https://itviec.com/blog/ai-match-introduction/) | N |
| S8 | ITviec | [FAQ: Lời mời công việc dành cho ứng viên](https://itviec.com/blog/faq-chuc-nang-loi-moi-cong-viec-danh-cho-ung-vien/) | N |
| S9 | ITviec | [Quản lý CV](https://itviec.com/profile-cv/manage-cv/) | N |
| S10 | Workable | [Product overview](https://workable.com/product-overview) · [Features](https://workable.com/features) | N |
| S11 | Workable | [Candidate evaluation](https://www.workable.com/features/candidate-evaluation) | N |
| S12 | Workable | [Workable AI features — complete guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) | N |
| S13 | Workable | [Help — data retention](https://help.workable.com/hc/en-us/articles/360041472254) · [GDPR compliance tools](https://resources.workable.com/backstage/meet-gdpr-compliance-tools-workable) | N |
| S14 | Workable | [Interview questions generator](https://www.workable.com/interview-questions-generator) · [Help](https://help.workable.com/hc/en-us/articles/18602479118615) | N |
| S15 | Workable | [Recruiting software](https://workable.com/recruiting-software) | N |
| S16 | LinkedIn | [AI transparency — Hire](https://business.linkedin.com/hire/ai-transparency/hire) | N |
| S17 | LinkedIn | [Hiring Assistant](https://business.linkedin.com/hire/hiring-assistant) · [Recruiter](https://business.linkedin.com/hire/recruiter) | N |
| S18 | LinkedIn | [Hiring Assistant executive summary (PDF)](https://business.linkedin.com/content/dam/lem/business/en/hire/hiring-assistant/LTS-hiring-assistant-ES-v01.pdf) | N |
| S19 | Textkernel | [Search & Match specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) · [Extract](https://textkernel.com/solution/extract) | N |
| S20 | Textkernel | [CV anonymization](https://developer.textkernel.com/Parser/master/data_model/cv-anonymization/) | N |
| S21 | OpenCATS | [Introduction and overview](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) | N |
| S22 | OpenCATS | [FitSmallBusiness review](https://fitsmallbusiness.com/opencats-review) | B |
| S23 | OpenCATS | [TrustRadius](https://www.trustradius.com/products/opencats/details) | B |

## 7. Việc còn phải làm

| Việc | Ai | Xong khi |
|---|---|---|
| Mở từng link [S…], tìm đúng câu cho mỗi ô ● ◐, chụp màn hình vào phụ lục | *(chia theo sản phẩm, 2 sản phẩm/người)* | Không còn ô ● ◐ chưa đối chiếu |
| Lấp dấu ? ở VNW, TCV phần HR và CN8 | | Mỗi ? thành ● ◐ ○, hoặc ghi "không công bố" |
| Kiểm tra OpenCATS bản hiện tại có phân tích CV không (nguồn mâu thuẫn) | | Cài thử bằng Docker hoặc đọc mã nguồn |
| Nhóm duyệt MT5, MT6 và CN-Q1…Q5 | Cả nhóm | Ghi kết quả vào `phan-tich.md` §3.10 |
