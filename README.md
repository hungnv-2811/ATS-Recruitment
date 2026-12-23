# Hệ thống quản lý tuyển dụng và sàng lọc ứng viên tích hợp AI

Đồ án môn **Chuyên đề tổng hợp (607708)** — Nhóm 3.

> **SmartATS là hệ quản lý tuyển dụng open-source, kiến trúc đa ngành (industry-pluggable), pilot
> cho IT fresher/junior tại Việt Nam.** Ứng viên biết CV khớp JD bao nhiêu và thiếu gì *trước khi
> nộp*; HR xếp hạng CV với lý do rõ ràng; dữ liệu cá nhân được bảo vệ ở **cấp kiểu dữ liệu**
> (compile-time); mở ngành mới chỉ cần thêm **1 Industry Pack**.

Bối cảnh, vấn đề, người dùng và mục tiêu đo được: [`docs/project-brief.md`](docs/project-brief.md).

### Khác gì các sản phẩm đã có

AI chấm độ phù hợp CV ↔ JD **không còn là điểm khác biệt** — khảo sát ngày 08–13/12/2026
([`docs/khao-sat.md`](docs/khao-sat.md), mục 2.3) cho thấy TopCV (Toppy AI), ITviec (AI Match),
Workable và Jobscan đều đã có. SmartATS khác ở **cách làm**:

| | TopCV | ITviec | Workable | Jobscan | **SmartATS** |
|---|:-:|:-:|:-:|:-:|:-:|
| Nhãn nguồn điểm công khai (AI / Ngữ nghĩa / Từ khoá) | | | | | x |
| CV phải ẩn danh mới gửi được lên AI — **compiler chặn**, không chỉ là chính sách | | | | | x |
| Fallback 3 tầng, tầng cuối không cần mạng | | | | | x |
| Phục vụ fresher | x | ("không áp dụng cho vị trí fresher") | x | x | x |
| Ứng viên xem điểm trước khi nộp, miễn phí | trả phí | | | freemium | x |
| Tự host, mã nguồn mở, tiếng Việt | | | | | x |

Nguồn và cách tự kiểm chứng từng ô: [`docs/khao-sat.md`](docs/khao-sat.md) mục 2.3–2.5.

---

## 1. Chủ thể và luồng chính

Hệ thống có **2 chủ thể nghiệp vụ** (`HR`, `Ứng viên`) và **1 vai kỹ thuật** (`Quản trị viên` —
chỉ quản lý tài khoản, không tham gia nghiệp vụ tuyển dụng).

| Chủ thể     | Làm gì                                                                                      |
|-------------|---------------------------------------------------------------------------------------------|
| Ứng viên    | Đăng ký, quản lý **nhiều CV**, xem tin, nộp CV vào tin (biết % phù hợp trước khi nộp), xem trạng thái, tự xoá tài khoản và dữ liệu |
| HR          | Đăng/sửa/đóng tin, xem danh sách ứng viên đã được AI xếp hạng, chuyển trạng thái, hẹn phỏng vấn (có AI gợi ý câu hỏi), nhập đánh giá |
| Quản trị viên | Quản lý tài khoản, phân quyền                                                             |

Luồng cốt lõi (một chu trình):

```
Ứng viên nộp CV vào tin
  → AI ẩn danh CV, chấm % phù hợp (cả 2 phía cùng thấy)
  → HR xem danh sách đã xếp hạng
  → HR hẹn phỏng vấn
  → AI sinh bộ câu hỏi theo JD + CV của người đó
  → HR nhập đánh giá
  → Chuyển trạng thái ứng tuyển
```

## 2. Chức năng

| Nhóm | Chức năng |
|---|---|
| Tài khoản | Đăng ký/đăng nhập (Ứng viên & HR), phân quyền, quên mật khẩu, **ứng viên tự xoá tài khoản và dữ liệu cá nhân** (UC-12, NĐ 356/2025) |
| CV của Ứng viên | Upload nhiều CV (PDF/DOCX) hoặc tạo CV DOCX từ biểu mẫu, đặt tên, chọn mặc định, xem/tải lại, xóa |
| Tin tuyển dụng | HR tạo/sửa/đóng tin, đặt hạn và quyền lợi, quản lý ảnh; ứng viên tìm/lọc tin, xem quyền lợi/hạn, lưu tin, theo dõi HR và xem tin liên quan |
| Ứng tuyển | Ứng viên chọn 1 trong các CV → nộp vào tin; xem lịch sử |
| Quyền xem | Tin đóng chỉ xem được bởi HR chủ tin và ứng viên đã nộp; đánh giá phỏng vấn chỉ HR chủ tin xem được |
| **AI — chấm phù hợp** | Ẩn danh CV → LLM chấm điểm 0–100 + lý do; hiển thị cho cả HR và ứng viên, luôn kèm nhãn nguồn điểm |
| Hướng dẫn đọc điểm | Ứng viên thấy mức Khuyến nghị nộp (≥ 75) / Khớp một phần / Khớp còn ít, cảnh báo khi CV lặp từ khoá; nhắc "điểm không phải xác suất được tuyển" |
| Sàng lọc hàng loạt | HR chạy sàng lọc AI cho toàn bộ hồ sơ của một tin (nền, theo lô) |
| Hồ sơ ứng viên (HR) | Xem CV gốc, điểm AI, **hoạt động gần nhất** của ứng viên (chỉ hiển thị, không ảnh hưởng thứ tự xếp hạng) |
| Phỏng vấn | HR xếp lịch; **AI sinh câu hỏi phỏng vấn** từ JD + CV; nhập đánh giá |
| Trạng thái ứng tuyển | Đã nộp → Sàng lọc → Phỏng vấn → Nhận / Từ chối |
| Báo cáo | Dashboard số hồ sơ, tỉ lệ chuyển đổi, tuyển dụng theo tin |
| **Industry Pack** | Danh mục kỹ năng theo ngành, chọn bằng `AI_INDUSTRY`: `it` (mặc định), `marketing` (demo) — ADR-4 |

## 3. Kiến trúc — một dòng

> **Modular Monolith theo Clean Architecture, áp dụng Ports & Adapters cho hai năng lực AI
> (chấm phù hợp và sinh câu hỏi phỏng vấn)** — tách domain khỏi hạ tầng, thay thế nhà cung cấp
> AI được, kiểm thử không phụ thuộc dịch vụ ngoài.

3 module nghiệp vụ: `Recruitment` (Jobs + Candidates + CVs + Applications + Interviews),
`AiScreening` (2 port AI + `AnonymizedCv` + adapter thật + fallback 3 tầng), `Identity`
(User cho HR và Ứng viên, JWT, quên mật khẩu).

`AnonymizedCv` và bộ ẩn danh nằm **trong `AiScreening.Domain`** — đó là điều kiện để
constructor `internal` chặn được mọi nơi khác tự dựng CV "đã ẩn danh". Xem ADR-3.

Danh mục kỹ năng mà ẩn danh, phân tích JD và tầng Keyword dùng chung lấy từ **Industry Pack** đang
bật (`Industry/Packs/<id>.json`). Thêm ngành = thêm một file JSON, không sửa code lõi. Xem ADR-4.

Chi tiết thiết kế và lý do trong [`docs/architecture.md`](docs/architecture.md).

## 4. Công nghệ

- **Backend**: ASP.NET Core 10, EF Core 10, PostgreSQL 16
- **Queue**: Redis 7 (sàng lọc AI bất đồng bộ)
- **Frontend**: Blazor Server (fallback: Swagger UI cho demo)
- **AI**: OpenAI SDK (chính) + Embedding + Keyword matching (fallback 3 tầng)
- **Email**: SMTP qua `IEmailSender`; dev dùng MailHog (không gửi ra Internet)
- **Deploy**: Docker Compose (db, queue, api, worker, web, mailhog)

## 5. Cấu trúc thư mục

```
ATS-Recruitment/
├── src/
│   ├── Shared/
│   │   ├── ATS.SharedKernel/             # Entity<TId>, Result<T>, Error, IEmailSender
│   │   └── ATS.Persistence/              # AtsDbContext + Migrations
│   ├── Modules/                          # 3 module × 3 project = 9
│   │   ├── Recruitment/                  # Domain, Application, Infrastructure
│   │   ├── AiScreening/                  # 2 port AI + AnonymizedCv + pipeline fallback
│   │   └── Identity/                     # User, JWT, quên mật khẩu
│   ├── Hosts/
│   │   ├── ATS.Api/                      # Web API + Composition Root
│   │   ├── ATS.Worker/                   # Consumer đọc Redis queue
│   │   └── ATS.Web/                      # Blazor
│   └── Tests/
│       ├── ATS.AiScreening.Tests/
│       ├── ATS.Recruitment.Tests/
│       ├── ATS.ArchitectureTests/        # 10 quy tắc (14 test), ép bằng reflection
│       └── ATS.IntegrationTests/
├── docker/                               # Dockerfile + docker-compose.yml
├── docs/                                 # Tài liệu thiết kế
├── .github/                              # CI, CODEOWNERS, templates
├── Directory.Build.props                 # TargetFramework dùng chung
├── Directory.Packages.props              # version của mọi package (CPM)
├── global.json                           # feature band của SDK; CI đọc thẳng file này
└── ATS.sln
```

## 6. Tài liệu

| File | Nội dung |
|---|---|
| [`docs/project-brief.md`](docs/project-brief.md) | Bối cảnh, vấn đề, người dùng, mục tiêu đo được, định vị, phạm vi không làm |
| [`docs/khao-sat.md`](docs/khao-sat.md) | Khảo sát bản chốt 19/12/2026: lý do tồn tại, 8 sản phẩm, công nghệ của họ, khác biệt, pháp lý, phiếu người dùng, nguồn |
| [`docs/phan-tich.md`](docs/phan-tich.md) | Phân tích yêu cầu: tác nhân, FR-01…FR-24 và FR-29…FR-33, use case, trạng thái, NFR-01…NFR-14 có tiêu chí đo, RB1–RB10, truy vết |
| [`docs/architecture.md`](docs/architecture.md) | Kiến trúc: ràng buộc, 4 quyết định lớn (ADR-1…4), đánh đổi |
| [`docs/use-cases.md`](docs/use-cases.md) | Tác nhân, use case, sơ đồ, trạng thái |
| [`docs/wireframes.md`](docs/wireframes.md) | Bố cục & hành vi từng màn hình, bản đồ màn hình → tuần |
| [`docs/database-design.md`](docs/database-design.md) | ERD, bảng, quan hệ, khóa ngoại |
| [`docs/contracts.md`](docs/contracts.md) | Port/Interface & DTO (contract-first) |
| [`docs/ai-integration.md`](docs/ai-integration.md) | Prompt, pipeline, fallback, chi phí |
| [`docs/weekly-plan.md`](docs/weekly-plan.md) | Kế hoạch 10 tuần theo milestone |
| [`docs/team-assignment.md`](docs/team-assignment.md) | Phân công 4 thành viên theo module |
| [`docs/code-review.md`](docs/code-review.md) | Checklist review |
| [`docs/worklog/`](docs/worklog/README.md) | Báo cáo công việc hàng tuần của từng thành viên + bảng tiến độ chung |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | Nhánh, commit, PR |

## 7. Chạy thử

```bash
cp docker/.env.example docker/.env     # điền OPENAI_API_KEY nếu có; để trống vẫn chạy được
docker compose -f docker/docker-compose.yml up -d
```

| Dịch vụ | Địa chỉ |
|---|---|
| API | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| Web (Blazor) | http://localhost:8081 |
| MailHog (xem mail khi dev) | http://localhost:8025 |

Đổi ngành: đặt `AI_INDUSTRY=marketing` trong `docker/.env` rồi build lại `api` và `worker`
(`/health` trả trường `industry` để kiểm). Pack `marketing` ở mức demo — xem mục 9.

Không có `OPENAI_API_KEY` thì hệ thống vẫn chạy: đặt `AI_PROVIDER=Fake` trong `docker/.env`,
hoặc để pipeline rơi xuống `KeywordScoringAdapter` — tầng này không cần mạng, không tốn tiền.

Cổng bị dự án khác chiếm thì đổi trong `docker/.env` (ví dụ `API_PORT=18080`), **đừng sửa
`docker-compose.yml`**. Xem [`CONTRIBUTING.md`](CONTRIBUTING.md) mục 7.

Migration và dữ liệu demo tự chạy lúc API khởi động (`DB_AUTO_MIGRATE=true`,
`DB_SEED_DEMO_DATA=true` trong `docker/.env`), nên sau `up -d` là có ngay 3 schema, 17 bảng và
dữ liệu để demo — **không cần** `OPENAI_API_KEY`. Seed idempotent: khởi động lại không nhân đôi.

### Cho máy khác truy cập (Cloudflare Tunnel)

Chỉ cần mở cổng web (8081) — giao diện tự gọi API bên trong mạng docker.

```bash
winget install --id Cloudflare.cloudflared             # một lần
cloudflared tunnel --url http://localhost:8081         # in ra link https://xxxx.trycloudflare.com
```

Gửi link đó cho người khác. Để link trong email "quên mật khẩu" trỏ đúng, đặt
`WEB_BASE_URL=https://xxxx.trycloudflare.com` trong `docker/.env` rồi
`docker compose -f docker/docker-compose.yml up -d api`. Link chỉ sống khi máy đang bật,
docker đang chạy và cửa sổ `cloudflared` còn mở; mỗi lần chạy lại là một link mới. Ai có link
cũng đăng nhập được bằng tài khoản demo — tắt tunnel (Ctrl+C) sau buổi demo.

### Tài khoản demo

| Vai | Email | Mật khẩu |
|---|---|---|
| Quản trị viên | `admin@ats.local` | `Admin@123` |
| HR | `hr1@ats.local` … `hr3@ats.local` | `Demo@123` |
| Ứng viên | `ungvien1@ats.local` … `ungvien8@ats.local` | `Demo@123` |

Chỉ dùng cho môi trường dev/demo. Deploy thật: đặt `DB_SEED_DEMO_DATA=false` và đổi
`SEED_ADMIN_PASSWORD`.

### Kịch bản demo 5 phút

1. Đăng nhập `ungvien1@ats.local` → **Việc làm** → mở một tin → chọn CV → **Xem độ phù hợp**
   (điểm kèm nhãn nguồn; bấm lần hai trúng cache, không trừ lượt) → **Ứng tuyển**.
2. Đăng nhập `hr1@ats.local` → **Tin của tôi** → **Ứng viên** → **Chạy sàng lọc AI** (thanh tiến
   độ chạy qua worker) → mở một hồ sơ → **Hẹn phỏng vấn** → **Gợi ý câu hỏi** → lưu → mở
   http://localhost:8025 thấy thư mời.
3. **Nhập đánh giá** → chuyển trạng thái → **Báo cáo** xem dashboard (tỉ lệ cache, nguồn điểm).
4. (Tuỳ chọn, dữ liệu cá nhân) Đăng nhập một ứng viên đã nộp đơn → **Tài khoản** → xoá tài khoản →
   đăng nhập lại HR: hồ sơ vẫn trong tin nhưng tên là "Ứng viên đã xoá dữ liệu", không có email,
   không tải được CV.

### Kiểm thử

```bash
dotnet build          # 0 warning (TreatWarningsAsErrors)
dotnet test           # 571 test (24/12/2026): unit, ArchitectureTests (14), integration + end-to-end
```

Bộ test `Category=Postgres` (migration, seeder, SQL báo cáo, quota, nộp đơn đồng thời) chỉ chạy
khi có biến `ATS_TEST_POSTGRES`; CI luôn đặt biến này và dùng service `postgres:16`. Chạy ở máy
khi `docker compose` đang bật (test tự tạo database `ats_test_<guid>` riêng rồi xoá, không đụng
dữ liệu demo):

```bash
ATS_TEST_POSTGRES="Host=localhost;Port=5432;Username=ats;Password=Dev_Password123!;Database=postgres" \
  dotnet test --filter Category=Postgres     # đổi Port theo DB_PORT trong docker/.env
```

Máy bật **Windows Smart App Control** sẽ chặn nạp DLL vừa build nên `dotnet test` trên Windows
báo "An Application Control policy has blocked this file". Đừng tắt chính sách bảo mật — chạy
test trong WSL Ubuntu (có .NET 10 SDK) hoặc để CI trên GitHub Actions chạy.

## 8. Dữ liệu cá nhân và căn cứ pháp lý

CV chứa họ tên, số điện thoại, email, địa chỉ, học vấn — dữ liệu cá nhân theo **Luật Bảo vệ dữ
liệu cá nhân** và **Nghị định 356/2025/NĐ-CP** (hiệu lực 01/01/2026, **thay thế NĐ 13/2023**);
chế tài vi phạm ở **Nghị định 330/2026/NĐ-CP**. Chi tiết: [`docs/khao-sat.md`](docs/khao-sat.md) chương 3.

| Yêu cầu | Cách SmartATS đáp ứng | Ở đâu |
|---|---|---|
| Bảo vệ dữ liệu khi xử lý bằng AI | CV phải qua `SimpleAnonymizer` thành `AnonymizedCv` mới vào được port AI; constructor `internal` + ArchitectureTests nên **không biên dịch được** nếu gửi CV thô | ADR-3 |
| Quyền yêu cầu xoá dữ liệu | Ứng viên tự xoá tài khoản và dữ liệu (UC-12): xoá nội dung cá nhân, giữ dòng lịch sử không còn định danh | `POST /api/me/delete` |
| Tối thiểu hoá | Log không chứa nội dung CV; HR chỉ thấy *một mốc* hoạt động gần nhất, không thấy ứng viên nộp tin nào khác | ai-integration §7, contracts §8.4 |
| Không để máy tự ra quyết định bất lợi | Điểm AI chỉ để xếp hạng/gợi ý; không có tự động loại; HR luôn xem được CV gốc và đổi trạng thái kể cả khi AI lỗi | RB9 |

Đây là đồ án học, nhóm không phải luật sư. Triển khai thương mại cần rà soát thêm (ví dụ: nhân
sự bảo vệ dữ liệu — Điều 13 NĐ 356; điều kiện dịch vụ xử lý dữ liệu khi gửi sang nhà cung cấp AI
nước ngoài).

## 9. Giới hạn đã biết

- **Chưa benchmark độ chính xác** của 3 tầng chấm điểm so với người chấm (kế hoạch: 20 cặp CV–JD IT).
- Pack **`marketing` mới ở mức demo** — chứng minh kiến trúc Industry Pack, chưa kiểm độ chính xác.
- **Khảo sát người dùng sơ cấp chưa thu kết quả**; nhu cầu hiện dựa trên báo cáo thứ cấp
  (JobsGO, Jobscan, Huntr) — mẫu không đại diện riêng cho sinh viên IT Việt Nam.
- Ẩn danh bằng luật gỡ họ tên, email, điện thoại, địa chỉ, ngày sinh của chính chủ CV (kể cả viết lại
  trong ô tự do) nhưng vẫn có thể sót tên người khác, tên công ty cũ, địa chỉ lạ; bản dùng LLM
  (`IPiiRedactor`) để phase sau. Danh sách giới hạn: `docs/ai-integration.md` mục 3.
- **Job xoá hồ sơ hết hạn (FR-21, UC-13) mặc định tắt** vì không hoàn tác được. Đặt `RETENTION_MODE=DryRun`
  trong `docker/.env` để chỉ đếm (xem log `retention.run`), `Delete` để xoá thật.
- Nhật ký chấm điểm (FR-19) chưa có API/màn hình đọc; FR-20 (tính MT1 từ nhật ký) chưa làm.
- Nhận xét phỏng vấn của HR là văn bản tự do và được giữ khi ứng viên xoá dữ liệu — giao diện
  nhắc HR không ghi thông tin cá nhân vào đây.

## 10. Nhóm

Nhóm 3 — 4 thành viên, xem [`docs/team-assignment.md`](docs/team-assignment.md).
