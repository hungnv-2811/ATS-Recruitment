# Bổ dọc UC-05 — Xem trước điểm

> 20/12/2026 · Nhóm 3 · Giai đoạn Thiết kế. Đi một use case từ màn hình xuống DB để kiểm tra yêu cầu ở
> `phan-tich.md` ghép lại có thành một luồng chạy được không. UC-05 được chọn vì nó chạm cả ba trụ: điểm
> (QĐ-C2), ẩn danh (QĐ-C3), chi phí (RB2).

Mỗi điểm có nhãn nguồn, vì tài liệu này **chưa phải đặc tả chuẩn**:

| Nhãn | Nghĩa |
|---|---|
| **[TL]** | Tài liệu nền nói (`use-cases.md`, `phan-tich.md`) — là chuẩn |
| **[CODE]** | Đọc lướt code trên `main` ngày 20/12/2026 thấy vậy — cần đọc kỹ ở bước đánh giá code |
| **[ĐX]** | Đề xuất của nhóm, chưa duyệt — không dùng làm chuẩn để chấm code |

## 1. Luồng tổng thể

```mermaid
sequenceDiagram
    actor UV as Ứng viên
    participant W as Blazor (ATS.Web)
    participant A as API score-preview
    participant H as PreviewScoreHandler
    participant R as Recruitment (CV, tin)
    participant N as Bộ ẩn danh
    participant C as Cache điểm
    participant Q as Hạn mức
    participant P as Pipeline 3 tầng

    UV->>W: chọn CV, bấm "Xem độ phù hợp"
    W->>A: POST /api/ai/score-preview {cvId, jobId}
    A->>H: HandleAsync(userId, request)
    H->>R: lấy CV, kiểm chủ sở hữu
    H->>R: lấy tin, kiểm đang mở
    H->>N: ẩn danh văn bản CV
    H->>C: tra cache theo khoá nội dung
    alt trúng cache
        C-->>H: kết quả cũ (không trừ lượt)
    else trượt cache
        H->>Q: trừ 1 lượt (nguyên tử)
        alt hết lượt
            Q-->>H: từ chối → 429
        else còn lượt
            H->>P: chấm AI → Ngữ nghĩa → Từ khoá
            P-->>H: điểm + nguồn + điểm mạnh/thiếu
            H->>C: ghi cache (trừ Từ khoá)
        end
    end
    H-->>W: điểm, nguồn, lượt còn lại, hướng dẫn đọc điểm
```

## 2. Thứ tự kiểm tra trong handler

| # | Bước | Thất bại thì | Nguồn |
|---|---|---|---|
| 1 | CV tồn tại **và** thuộc ứng viên đang đăng nhập | **404** (như không tồn tại, không lộ id nào có thật) | [TL] NFR-01, RB8 · [CODE] |
| 2 | Tin tồn tại và đang mở | 404 | [TL] UC-05 · [CODE] |
| 3 | CV trích được chữ | 400, gợi ý tải bản có chữ | [TL] UC-05 luồng phụ · [CODE] |
| 4 | Ẩn danh văn bản CV → `AnonymizedCv` | — | [TL] NFR-03 · [CODE] |
| 5 | Tính khoá cache từ **CV đã ẩn danh** + JD + mô hình + phiên bản prompt | — | [TL] NFR-06 · [CODE] |
| 6 | Tra cache; trúng thì trả ngay, **không trừ lượt** | — | [TL] UC-05 bước 4 · [CODE] |
| 7 | Trượt cache: **trừ lượt trước khi chấm**, nguyên tử | 429, kèm giờ cấp lại | [TL] RB2, NFR-06 · [CODE] |
| 8 | Chấm qua pipeline; trần thời gian trong pipeline, quá trần thì tầng Từ khoá trả điểm | không bao giờ trả lỗi timeout | [TL] NFR-07 · [CODE] |
| 9 | Ghi cache nếu nguồn không phải Từ khoá | — | [CODE] |
| 10 | Ghi nhật ký lần chấm (cả trúng cache) | — | [TL] FR-19 — `scoring_logs` |

**Vì sao bước 6 phải trước bước 7:** đã có điểm trong cache tức là đã trả tiền rồi; xem lại không tốn gì
nên không được tính lượt (RB2).

**Vì sao khoá cache tính từ CV đã ẩn danh** (bước 5): hai CV chỉ khác tên, tuổi, giới tính cho cùng
`AnonymizedCv` (NFR-05 mức 1) → cùng khoá → cùng điểm. Công bằng mức 1 được bảo đảm **bởi cache**, không
cần so điểm.

## 3. Đề xuất đã rút sau khi lướt code

Ghi lại để không ai lấy lại làm chuẩn.

| Đề xuất cũ (buổi 20/12) | Code làm | Vì sao code đúng hơn |
|---|---|---|
| Trừ lượt **sau** khi chấm xong, để chấm lỗi thì không mất lượt | Trừ **trước** khi chấm | 200 request cùng lúc đều thấy "còn lượt" rồi cùng chấm → vượt hạn mức, vỡ ngân sách. Trừ trước nguyên tử thì đúng 20 lượt đi qua (TN-DB2). Mất một lượt khi chấm lỗi là cái giá nhỏ hơn |
| CV của người khác trả 403 | Trả 404 | 403 xác nhận "id này có thật nhưng không phải của bạn"; 404 không lộ gì |
| Điểm Từ khoá không cache là **trái** QĐ-C2 | Không cache Từ khoá, có lý do | Từ khoá chạy local, miễn phí, cùng đầu vào luôn ra cùng điểm; không cache thì lần sau còn cơ hội gọi được AI. Câu thật sự còn mở nằm ở mục 5 |

## 4. Hợp đồng trả về

[CODE] `ScorePreviewResponse` gồm: điểm, tóm tắt, điểm mạnh, điểm thiếu, nguồn điểm (`AdapterUsed`), trúng
cache hay không, số lượt còn lại hôm nay, hướng dẫn đọc điểm (`FitGuidance`: mức gợi ý, ngưỡng, nghi nhồi
từ khoá).

[TL] NFR-10: mọi chỗ hiện điểm phải kèm nguồn. [TL] QĐ-C2: điểm tầng thấp hiện nhãn "tạm thời" cho cả hai
phía — cần kiểm ở bước đánh giá code: nhãn này ở màn xem trước được suy từ `AdapterUsed` (qua `ScoreTier`)
hay chưa có.

[ĐX] Khi trúng cache, giao diện ghi rõ "không tốn lượt", để ứng viên không ngại xem lại.

## 5. Câu còn mở

| # | Câu hỏi | Vì sao quan trọng | Ai quyết |
|---|---|---|---|
| M1 | Ứng viên xem trước được điểm **AI** (đã vào cache) trong khi hồ sơ của HR đang giữ điểm **Từ khoá tạm thời** cho cùng CV và tin. HR thấy điểm AI ở **lần đọc kế tiếp** (đọc cache khi hiển thị) hay phải đợi **chạy lô** lại? | Điểm khác biệt số 1 của sản phẩm: "hai phía thấy cùng một điểm". Hai cách đều hợp QĐ-D5 (không tự chấm lại) | Nhóm, **đã chốt 23/12/2026**: đổi ngay khi ứng viên xem trước, xem QĐ-D5 |
| M2 | Lượt được cấp lại lúc 00:00 UTC [CODE], tức **07:00 giờ Việt Nam**. Giữ, hay đổi sang 00:00 giờ Việt Nam? | Thông báo cho người dùng phải khớp giờ họ sống | Nhóm |
| M3 | Trần thời gian 30 giây chia cho các tầng thế nào (AI được bao nhiêu giây, còn lại bao nhiêu cho tầng dưới)? | NFR-07: toàn request ≤ 30 s, kể cả khi AI hết trần | Đọc `AiScoringPipeline` ở bước đánh giá code |
| M4 | Nhật ký FR-19 ghi ở handler hay trong `CachedScoringService`? | Phải ghi được cả trường hợp trúng cache, và dùng chung cho lô (UC-03) | **Đã chốt**: ở handler, vì chỉ handler biết đây là xem trước hay lô và điểm có được áp vào đơn không |

## 6. Bảng chạm dữ liệu

| Dữ liệu | Đọc / ghi | Nguồn |
|---|---|---|
| `recruitment.cvs` | đọc (chủ sở hữu, văn bản trích xuất) | [TL] UC-01 |
| `recruitment.jobs` | đọc (trạng thái, JD) | [TL] |
| `aiscreening.ai_score_cache` | đọc, ghi | [TL] UC-05 bước 4 |
| `aiscreening.ai_usage_quotas` | ghi nguyên tử | [TL] NFR-06 |
| Nhật ký lần chấm (FR-19) | ghi | [TL] FR-19, QĐ-D4, QĐ-D6 — `scoring_logs` |
