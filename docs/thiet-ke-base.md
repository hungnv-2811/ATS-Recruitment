# Thiết kế base project SmartATS

> Bản 23/12/2026 · Nhóm 3 · Gốc: `phan-tich.md` (FR, NFR, QĐ-C, QĐ-D). Code base mẫu: thư mục `SmartATS-base` (ngoài repo)
> (build sạch, 43/43 test xanh). Base **không thay** repo `ATS-Recruitment`; nó là bản lõi đúng tài liệu để
> so với repo, rồi chép từng phần đã chứng minh qua repo.

## 1. Chức năng chính → công nghệ → tham khảo

| Chức năng (mã) | Công nghệ chọn | Vì sao (ràng buộc) | Tham khảo |
|---|---|---|---|
| Kiến trúc chung (RB1, RB6, NFR-14) | Modular Monolith + Clean Architecture + Ports & Adapters, .NET 10 | 4 người × 10 tuần: không microservices; ranh giới module ép bằng test | [Microsoft – Common web app architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) · [Cockburn – Hexagonal architecture](https://alistair.cockburn.us/hexagonal-architecture/) · [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd) |
| API (mọi FR) | ASP.NET Core Minimal API | Ít code nghi thức, hợp nhóm nhỏ | [Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis) |
| Giao diện (FR-05, 06, 11, 13) | Blazor Server (giữ của repo) | Một ngôn ngữ C# cho cả nhóm | [Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/) |
| Lưu trữ (mọi FR) | PostgreSQL 16 + EF Core 10 (Npgsql) | Miễn phí, chạy Docker, đủ cho 5.000 hồ sơ (NFR-09) | [Npgsql EF Core](https://www.npgsql.org/efcore/) |
| Đăng nhập, mật khẩu (FR-01, 02, NFR-02) | JWT Bearer + BCrypt (giữ của repo) | Chuẩn phổ biến; token đặt lại lưu hash | [BCrypt.Net-Next](https://github.com/BcryptNet/bcrypt.net) |
| Trích chữ CV (FR-03) | PdfPig (PDF), Open XML SDK (DOCX) (giữ của repo) | Mã nguồn mở, không gọi dịch vụ ngoài (RB3) | [PdfPig](https://github.com/UglyToad/PdfPig) · [Open XML SDK](https://github.com/dotnet/Open-XML-SDK) |
| Ẩn danh (NFR-03, 04, 05) | Kiểu `AnonymizedCv` constructor `internal` + regex + xoá giá trị đã khai + cổng `IPiiRedactor` (LLM) | Compiler chặn CV thô tới AI; ngưỡng theo nhóm QĐ-C3 | [Microsoft Presidio](https://microsoft.github.io/presidio/) (tham khảo cách chia "recognizer" theo loại PII) |
| Chấm điểm (FR-06, 12, 22, RB2, RB7) | Pipeline 3 tầng: OpenAI → Embedding → Từ khoá; điểm chính thức theo thứ bậc tầng | Hết tiền/mất mạng vẫn có điểm; đổi nhà cung cấp AI chỉ thay adapter | [openai-dotnet](https://github.com/openai/openai-dotnet) |
| Hàng đợi lô (FR-12, NFR-08) | Redis 7 **Streams** + consumer group (QĐ-D7) | Có sẵn xác nhận (XACK) và giao lại việc treo (XAUTOCLAIM) | [Redis Streams](https://redis.io/docs/latest/develop/data-types/streams/) · [XAUTOCLAIM](https://redis.io/docs/latest/commands/xautoclaim/) · [StackExchange.Redis Streams](https://stackexchange.github.io/StackExchange.Redis/Streams.html) |
| Nhật ký chấm (FR-19, 20, NFR-12) | Bảng append-only `scoring_log` | EU AI Act yêu cầu lưu vết; nguồn đo MT1 | `khao-sat.md` §2.6 |
| Thời gian trong test (FR-21, NFR-08) | `TimeProvider` có sẵn của .NET | Test "ngày 29 / ngày 31", "quá 60 giây" mà không phải chờ thật | [TimeProvider](https://learn.microsoft.com/en-us/dotnet/standard/datetime/timeprovider-overview) |
| Triển khai (RB5, NFR-13) | Docker Compose (giữ của repo) | Một lệnh, máy 8 GB | — |

## 2. Base có gì, khớp repo đến đâu

| Thành phần base | So với repo `ATS-Recruitment` | Ghi chú |
|---|---|---|
| `SharedKernel` (Entity, Result, Error) | **Khớp** — chép nguyên | Code repo đã tốt |
| `Application` state machine | **Khớp**, thêm `RejectedAt`, `ConsentToKeep`, `AnonymizedAt` | Cần cho FR-21, FR-23 |
| `RetentionPolicy` (QĐ-C1) | **Khớp** logic, đổi tham số sang `Application` | |
| `Cv.Upload` bắt buộc đồng ý | **Mới** (FR-23 "Chưa") | |
| `AnonymizedCv` constructor `internal` | **Khớp** | Trụ cột NFR-03 |
| `Anonymizer` | **Khác**: thêm dòng có nhãn (giới tính, năm sinh, tuổi, địa chỉ), SĐT có khoảng trắng, email dạng né, và **xoá giá trị đã khai ở tài khoản** | Lớp "đã khai" là **đề xuất mới**, QĐ-C3 chưa nhắc — cần nhóm duyệt |
| `ScoreTier` | **Khác**: enum thay cho chuỗi tên adapter | Bớt lỗi gõ sai chuỗi |
| `OfficialScore` | **Khác**: gộp cache + điểm chính thức, **lưu cả điểm Từ khoá** | Sửa chỗ FR-22 "Một phần" |
| `ScoringLogEntry` (FR-19) | **Mới** (repo chỉ log console) | |
| `ApplicationScreening.Release` | **Mới**: đường "Đang chấm → Chưa chấm" | NFR-08 |
| `RedisStreamsScreeningQueue` | **Khác**: Streams thay LIST + RPOP | QĐ-D7 |
| `AiScoringPipeline` | **Khớp** cách dùng ngân sách thời gian; thêm: pipeline tự gán tầng | |
| `PreviewOutcomeRule` (FR-20), `Ranking` (FR-11) | **Mới** | QĐ-D4, QĐ-C2 quy tắc 5 |
| Identity, EF Core, OpenAI/Embedding, Industry Pack, trích chữ CV, Blazor, email, phỏng vấn, Docker | **Chưa có trong base** — dùng lại của repo | Các phần này "Có" trong `phan-tich.md`, tài liệu không đòi đổi |

## 3. Sơ đồ

### 3.1. Kiến trúc tổng thể

```mermaid
flowchart TB
    subgraph Hosts
        WEB[ATS.Web<br/>Blazor Server]
        API[ATS.Api<br/>Minimal API]
        WK[ATS.Worker<br/>chấm lô + UC-13]
    end
    subgraph Modules
        ID[Identity]
        RC[Recruitment]
        AI[AiScreening]
    end
    SK[SharedKernel]
    PG[(PostgreSQL)]
    RD[(Redis Streams)]
    OAI[[OpenAI]]

    WEB -->|HTTP| API
    API --> ID & RC & AI
    WK --> AI & RC
    ID & RC & AI --> SK
    RC -. "cổng IScreeningDataReader" .-> AI
    AI --> PG
    RC --> PG
    ID --> PG
    API -->|XADD| RD
    WK -->|XREADGROUP / XAUTOCLAIM / XACK| RD
    AI -->|"chỉ AnonymizedCv"| OAI
```

### 3.2. Chiều phụ thuộc trong một module

```mermaid
flowchart LR
    D[Domain<br/>entity, quy tắc, cổng] --> SK[SharedKernel]
    A[Application<br/>luồng nghiệp vụ] --> D
    I[Infrastructure<br/>adapter: Redis, EF, OpenAI] --> A
    H[Host<br/>Api / Worker] --> I
```

Mũi tên chỉ đi vào trong. Domain không biết Redis, EF hay OpenAI là gì; test `ArchitectureTests` hỏng ngay
nếu ai thêm tham chiếu sai.

### 3.3. Dữ liệu lõi chấm điểm

```mermaid
erDiagram
    APPLICATION ||--|| APPLICATION_SCREENING : "trạng thái chấm"
    APPLICATION_SCREENING }o--o| OFFICIAL_SCORE : "Key"
    OFFICIAL_SCORE ||--o{ SCORING_LOG : "Key"
    APPLICATION {
        guid id
        enum status
        bool consent_to_keep
        datetime rejected_at
        datetime anonymized_at
    }
    APPLICATION_SCREENING {
        guid application_id
        enum status
        string key
    }
    OFFICIAL_SCORE {
        string key "hash(CV ẩn danh, JD, model, prompt)"
        int score
        enum tier
        string adapter
    }
    SCORING_LOG {
        guid id
        string key
        enum mode "Preview / Batch"
        guid requested_by "null sau UC-12"
        string cv_hash
        enum kind "CacheHit / NewScore / Upgraded / KeptHigher"
    }
```

### 3.4. Luồng chấm (dùng chung cho xem trước và lô)

```mermaid
sequenceDiagram
    participant C as Ứng viên / Worker
    participant S as ScoreCvService
    participant N as Anonymizer
    participant R as OfficialScore
    participant Q as Hạn mức
    participant P as Pipeline
    participant L as Nhật ký FR-19

    C->>S: ScoreAsync(CV thô, JD)
    S->>N: ẩn danh
    N-->>S: AnonymizedCv
    S->>R: tìm theo Key
    alt đã có tầng AI
        S->>L: CacheHit
        S-->>C: điểm chính thức (không tốn tiền, không trừ lượt)
    else chưa có hoặc chỉ là tạm thời
        opt xem trước
            S->>Q: trừ 1 lượt
        end
        S->>P: AI → Embedding → Từ khoá
        P-->>S: kết quả + tầng
        S->>R: Offer(kết quả) — chỉ nâng, không hạ
        S->>L: NewScore / Upgraded / KeptHigher
        S-->>C: điểm chính thức (có nhãn "tạm thời" nếu chưa phải AI)
    end
```

### 3.5. Worker chết không mất việc

```mermaid
sequenceDiagram
    participant API
    participant RS as Redis Stream
    participant A as Worker A
    participant B as Worker B

    API->>RS: XADD việc #1
    A->>RS: XREADGROUP ">" → nhận #1
    A->>A: Đang chấm...
    Note over A: chết, không XACK
    B->>RS: XAUTOCLAIM (treo > 60 s) → nhận lại #1
    B->>B: Release: Đang chấm → Chưa chấm → Đang chấm
    B->>B: chấm, lưu "Đã chấm"
    B->>RS: XACK + XDEL #1
```

## 4. Phần quan trọng nhất: lõi chấm điểm

SmartATS khác các sản phẩm đã khảo sát ở ba điểm (`khao-sat.md` §2.5): **cùng một điểm cho hai phía**,
**ẩn danh bằng compiler**, **luôn có điểm**. Cả ba nằm trong một luồng duy nhất — `ScoreCvService` — nên
base dồn công vào đây. Đi từng bước:

**Bước 1 — Ẩn danh trước mọi thứ.** `Anonymizer` là chỗ duy nhất tạo được `AnonymizedCv` (constructor
`internal`). Mọi tầng chấm (`IScoringTier`) và pipeline chỉ nhận `AnonymizedCv`, không nhận `string`. Nghĩa là
nếu ai đó viết code gửi CV thô lên OpenAI, chương trình **không biên dịch được** — không cần nhớ quy tắc. Ba
lớp ẩn danh đi theo nhóm ngưỡng QĐ-C3:

| Lớp | Bắt cái gì | Vì sao |
|---|---|---|
| Giá trị đã khai ở tài khoản | Tên, email, SĐT, địa chỉ của chính ứng viên, có dấu và không dấu | Tên không có định dạng, regex bắt recall 0 (QĐ-C3). Nhưng hệ thống **đã biết** tên người đang tải CV — xoá đúng chuỗi đó là cách rẻ nhất để lên gần 100% cho tên của chính họ |
| `IPiiRedactor` (tuỳ chọn, LLM) | Tên/địa chỉ còn sót | Cho phần còn lại tới ngưỡng ≥ 90% |
| Regex | Email (cả dạng `[at]`), SĐT 10/11 số có khoảng trắng, CCCD 9/12 số, link, dòng có nhãn giới tính/năm sinh/tuổi/địa chỉ | Có định dạng → 100% |

Mọi chỗ bị xoá thay bằng nhãn cố định (`[NAME]`, `[GENDER]`...). Nhờ vậy hai CV chỉ khác tên, giới tính,
tuổi, địa chỉ cho ra **cùng một chuỗi** — đó chính là NFR-05 mức 1 (test
`NFR05_muc1_cap_CV_chi_khac_PII_cho_AnonymizedCv_giong_het`). Năm sinh chỉ xoá khi có nhãn, nên
"2019 - 2022" trong kinh nghiệm còn nguyên (yêu cầu "0 xoá nhầm").

**Bước 2 — Khoá đầu vào.** `ScoreKey = SHA-256(CV đã ẩn danh, JD dạng chuẩn, model, phiên bản prompt)`.
Đây là quy tắc 1 và 4 của QĐ-C2 viết thành code: cùng đầu vào thì cùng khoá; đổi CV, JD, model hay prompt
là khoá mới, điểm cũ tự hết hiệu lực. Vì khoá tính **sau** ẩn danh, hai CV đối chứng ở bước 1 trúng cùng một
khoá → chênh điểm bằng 0 ở mọi tầng, không cần ngưỡng "≤ 5 điểm".

**Bước 3 — Một bản ghi điểm chính thức.** Repo hiện có hai nơi: cache theo nội dung (không lưu điểm Từ khoá)
và điểm theo đơn. Khi OpenAI lỗi, ứng viên xem trước được điểm Từ khoá nhưng điểm đó không lưu, HR chạy lô có
thể ra số khác — đó là lý do FR-22 ghi "Một phần". Base gộp lại thành **một** `OfficialScore` theo
`ScoreKey`, lưu mọi tầng. `ApplicationScreening` của HR không giữ điểm, chỉ trỏ tới `Key`. Hai phía đọc cùng
một bản ghi → không có cách nào thấy hai số khác nhau.

**Bước 4 — Chỉ nâng, không hạ.** `OfficialScore.Offer(kết quả)`:

| Kết quả mới so với đang lưu | Hành động | Ghi nhật ký |
|---|---|---|
| Tầng cao hơn | Thay | `Upgraded` |
| Tầng thấp hơn | Giữ cái cũ | `KeptHigher` |
| Cùng tầng | Giữ cái cũ (điểm ổn định) | `SameTier` |

Đã có tầng AI thì `ScoreCvService` trả luôn, không gọi pipeline, không trừ lượt (RB2). Chưa phải AI thì mỗi
lần **người dùng yêu cầu** (xem trước lại hoặc HR chạy lô) mới thử tầng cao hơn — không có Worker tự chấm lại
(QĐ-D5).

**Bước 5 — Pipeline luôn có điểm.** Các tầng trả phí thử từ cao xuống, dùng chung ngân sách 30 giây
(NFR-07); hết giờ hoặc lỗi thì chạy tầng Từ khoá — không mạng, không tiền. Pipeline **tự gán** tầng theo
adapter đã chạy, không tin giá trị adapter trả về, nên thứ bậc ở bước 4 không bị một adapter viết sai làm hỏng.

**Bước 6 — Ghi nhật ký mọi lần chấm (FR-19).** Mỗi lần gọi để lại một dòng: khoá, xem trước hay lô, ai yêu
cầu, mã băm CV, tầng, model, prompt, điểm, loại (`CacheHit`/`NewScore`/`Upgraded`/`KeptHigher`). Từ đây:
NFR-12 (mọi điểm chính thức có dòng `NewScore` hoặc `Upgraded` cùng khoá), FR-20 (lượt xem trước → nộp/không
nộp trong 72 giờ, `PreviewOutcomeRule`), QĐ-D6 (xoá tài khoản thì `requested_by = NULL`, giữ trường kỹ thuật).

**Vì sao phần này quan trọng nhất:** mọi lời hứa với người dùng trong khảo sát — điểm công bằng, minh bạch,
không lộ dữ liệu, không tốn tiền vô ích — đều phải đi qua đúng một hàm này. Làm đúng ở đây thì UI, API, Worker
chỉ là lớp vỏ gọi vào; làm sai ở đây thì không lớp vỏ nào sửa được.

## 5. Chuỗi quy tắc → test chứng minh

| Quy tắc tài liệu | Test trong base |
|---|---|
| §3.4 không nhảy cóc, Từ chối từ mọi trạng thái chưa kết thúc | `RecruitmentTests.Khong_nhay_coc...`, `Moi_trang_thai_chua_ket_thuc...` |
| QĐ-C1 ngày 29 / 31, đồng ý / rút đồng ý | `QDC1_tu_choi_ngay_29...`, `QDC1_co_dong_y...` |
| FR-23 đồng ý khi tải CV | `FR23_khong_dong_y...` |
| QĐ-C2 xem trước Từ khoá → lô AI → hai phía cùng thấy AI, một dòng nâng tầng | `OfficialScoreTests.Xem_truoc_ra_Tu_khoa_roi_lo_ra_AI...` |
| QĐ-C2 tầng cao lỗi lần sau → không hạ | `Tang_cao_loi_o_lan_sau...` |
| RB2 trúng cache không trừ lượt | `Da_co_diem_AI_thi_khong_goi_AI_lai...` |
| QĐ-C2 quy tắc 5 xếp theo tầng trước | `Diem_khac_tang_khong_so_voi_nhau...` |
| NFR-04 nhóm định dạng 100%, 0 xoá nhầm | `AnonymizerTests` (9 ca + `Khong_xoa_nham...`) |
| NFR-05 mức 1 | `NFR05_muc1...` |
| NFR-08 Worker chết không mất việc, không chấm đôi | `WorkerTests` (2 ca) |
| NFR-12, QĐ-D6 | `NFR12_...`, `QDD6_...` |
| QĐ-D4 cửa sổ 72 giờ | `ReportingAndKeywordTests.QDD4_*` (4 ca) |
| NFR-03, NFR-14 | `ArchitectureTests` (4 quy tắc) |

## 6. Việc tiếp theo

1. Nhóm duyệt mục 2 — đặc biệt lớp "xoá giá trị đã khai" và việc gộp cache với điểm chính thức.
2. Đọc code repo theo từng hàng "Khác" ở mục 2 để quyết định Giữ / Sửa.
3. Chép vào repo theo thứ tự nợ ở `phan-tich.md` §3.11: hàng đợi Streams → nhật ký FR-19 → ẩn danh → FR-21/23.
