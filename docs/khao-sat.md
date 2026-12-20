# Khảo sát — SmartATS (v2)

**Ngày viết:** 2026-12-13
**Phiên bản:** 2.0 (viết lại từ đầu theo brief v0.2 — multi-industry, pilot IT)
**Thay cho:** bản khảo sát tuần 1 (phần phiếu hỏi và khảo sát công nghệ của bản đó giữ ở Phụ lục A, B)
**Đi kèm:** [`project-brief.md`](project-brief.md) — bối cảnh, mục tiêu, định vị

> **Cách đọc tài liệu này:** Mỗi phát hiện có 3 phần: (1) Quote nguyên văn + nguồn, (2) Cách bạn tự kiểm chứng, (3) Hiểu điều này. Nếu khi bạn verify thấy khác, nói lại — tính năng sản phẩm thay đổi liên tục.

---

## Chương 1 — Khảo sát sản phẩm cạnh tranh

Đã chọn 4 sản phẩm sát mục tiêu Brief v0.2 (bỏ VietnamWorks, SHiring, LinkedIn, Greenhouse):

| # | Sản phẩm | Phân khúc | Vì sao chọn |
|---|----------|-----------|-------------|
| 1 | TopCV + Toppy AI | VN, đa ngành, platform | Dẫn đầu VN đa ngành — xác nhận khoảng trống |
| 2 | ITviec AI Match | VN, IT chuyên ngành | IT depth benchmark cho pilot phase |
| 3 | Workable | International enterprise ATS, đa ngành | Học cách công bố cơ chế AI của ATS doanh nghiệp |
| 4 | Jobscan | International, candidate-side, đa ngành | Học UI/UX preview % phù hợp cho ứng viên |

### 1.1. TopCV + Toppy AI

**Nguồn chính thức (đã khảo 2026-12-08):**
- Trang nhà tuyển dụng: https://tuyendung.topcv.vn/
- ToS mô tả tính năng: https://www.topcv.vn/dieu-kien-giao-dich-chung
- Privacy policy: https://www.topcv.vn/privacy-policy
- Giải thích công nghệ Toppy AI: https://vneconomy.vn/techconnect/topcv-hr-tech-hanh-trinh-phat-trien-nhan-tai-so-ben-vung.htm

**Quote nguyên văn:**
> "AI đề xuất ứng viên tiềm năng với tin đăng. Tự động đề xuất CV tiềm năng. Phân tích nội dung tin đăng tuyển dụng và CV ứng viên để đề xuất danh sách CV phù hợp. CV được gợi ý là ứng viên đang bật chế độ Tìm kiếm công việc. Nhà tuyển dụng có thể điều chỉnh chân dung Ứng viên để nhận được các CV đề xuất phù hợp hơn."

Từ ToS: "Phân tích mức độ phù hợp giữa hồ sơ xin việc (CV) và mô tả công việc (JD) — Cung cấp kết quả phân tích tự động" (có cho **cả ứng viên** — luồng bắt đầu bằng "Ứng viên đăng nhập & truy cập trang chi tiết việc làm" — trả phí).

**Ảnh minh họa**: banner hiện thẻ CV mẫu có "Độ phù hợp CV 80%" + tiêu đề "Tạo tin tuyển dụng với Toppy AI +".

**Cách bạn tự kiểm chứng:**
1. Mở https://tuyendung.topcv.vn/
2. Tìm hero section phía trên → chữ "AI" trong tiêu đề "Tuyển dụng Ứng viên phù hợp cùng AI"
3. Cạnh hero, ảnh thẻ CV mẫu → chữ "Độ phù hợp CV" kèm %
4. Scroll xuống → mục "AI đề xuất ứng viên tiềm năng"
5. Verify phần cho ứng viên: mở https://www.topcv.vn/dieu-kien-giao-dich-chung → Ctrl+F "Phân tích mức độ phù hợp giữa hồ sơ xin việc"

**Hiểu điều này:**
- TopCV **có AI matching cả 2 phía** (HR và ứng viên) — đúng với tuyên bố nhóm đã khảo trước
- "Toppy AI" là **hộp đen** — không công bố nguồn điểm, không công bố cơ chế fallback
- Tính năng cho ứng viên **trả phí** (bước "Thanh toán" trong ToS)
- Hệ sinh thái mở rộng: TopCV.vn + TestCenter.vn + **SHiring.ai** (ATS riêng)

**Khoảng trống cho SmartATS:**

| Giới hạn TopCV | Khoảng trống của ta |
|----------------|---------------------|
| Tính năng ứng viên trả phí | Miễn phí, self-host |
| Không công bố nguồn điểm | Nhãn `AI/Embedding/Keyword` công khai |
| Chỉ ứng viên có CV trên TopCV mới dùng | Ứng viên upload trực tiếp cho tổ chức tự chủ |
| Không công bố PII protection ở mức model | AnonymizedCv compile-time |

---

### 1.2. ITviec AI Match

**Nguồn chính thức (đã khảo 2026-12-08):**
- Blog chính thức: https://itviec.com/blog/ai-match-gioi-thieu/
- Ngày xuất bản: 24/07/2025, cập nhật 18/08/2025

**Quote nguyên văn:**
> "AI Match sử dụng trí tuệ nhân tạo (AI) để đề xuất những CV phù hợp với JD, dựa trên kỹ năng, kinh nghiệm và tiềm năng phát triển của ứng viên... Mỗi hồ sơ đều có điểm phù hợp và lý do đề xuất kèm theo."
>
> **"Lưu ý: AI Match không áp dụng cho các vị trí fresher."**

6 tiêu chí: Skills, Experience, Job Title, Projects, Domain relevance, writing quality. Ưu tiên ứng viên "active 30 ngày gần nhất". Gói Hot Job Plus hoặc Super Hot Job Plus.

**Cách bạn tự kiểm chứng:**
1. Mở https://itviec.com/blog/ai-match-gioi-thieu/
2. Ctrl+F "fresher" → chuỗi "AI Match không áp dụng cho các vị trí fresher" — **đây là khoảng trống cốt lõi**
3. Scroll xuống xem screenshot "Tab Được AI đề xuất" hiện 95%, 92%, 85% Smart Scoring
4. Ctrl+F "Hot Job Plus" → verify điều kiện gói

**Hiểu điều này:**
- ITviec AI Match **không phục vụ fresher** → **lý do SmartATS tồn tại cho pilot phase**
- Cơ chế "gửi lời mời công việc" rồi ứng viên đồng ý chia sẻ CV — đây là **privacy-by-consent** (khác với PII-by-compile-time của ta)
- Ưu tiên "active 30 ngày" là tín hiệu đơn giản mà có giá trị — SmartATS **nên học**

**Khoảng trống cho SmartATS:**

| Giới hạn ITviec | Khoảng trống của ta |
|------------------|---------------------|
| Không phục vụ fresher | **Pilot IT fresher/junior** |
| Không cho ứng viên preview % | UC-05 preview |
| Chỉ ghi "Smart Scoring" (hộp đen) | Nhãn nguồn điểm công khai |
| Không có sinh câu hỏi phỏng vấn | InterviewQuestionGenerator |
| Bắt buộc ứng viên phải đăng CV lên ITviec | Tổ chức nhận CV trực tiếp |
| Chỉ IT | Kiến trúc đa ngành (Industry Pack) |

**Điểm ITviec mạnh — SmartATS nên học:**
- Cơ chế "active candidate trong 30 ngày" → thêm `last_active_at` cho ứng viên (chi phí ~0.5 ngày)
- Luồng 5 tab (Được AI đề xuất → Đã xem → Đang yêu cầu → Đã chấp nhận → Đã đánh dấu) → tham khảo cho UI HR
- Hiển thị "3 lý do phù hợp" cụ thể — rõ ràng hơn 1 summary dài

---

### 1.3. Workable

**Nguồn chính thức (đã khảo 2026-12-13):**
- Homepage: https://www.workable.com/

**Quote nguyên văn:**
> "Workable là phần mềm dựa trên trí tuệ nhân tạo dành cho tuyển dụng và nhân sự. Một hệ thống quản lý ứng viên (ATS) sẽ tìm kiếm, sàng lọc và tương tác với ứng viên ngay trong Workable ATS. Bạn thiết lập mô hình hoạt động và các nguyên tắc, dữ liệu của bạn vẫn thuộc về bạn, và nền tảng này sẽ hoạt động với bất kỳ AI nào bạn tích hợp."
>
> "Hệ thống đánh giá mọi ứng viên tiềm năng dựa trên tối đa **14 tiêu chí công việc**, sau đó nhắn tin trực tiếp cho họ..."
>
> "Hệ thống chấm điểm từng ứng viên dựa trên tiêu chí tuyển dụng ngay khi họ nộp đơn, **kèm theo lý do giải thích**."

Các chỉ số: **35.000+ teams**, **400 triệu profiles** được tìm kiếm, **200+ job boards** distribution, **~2x response rate**.

**Đặc biệt — Open AI platform:**
> "Bring your own AI. Workable fits your AI strategy instead of replacing it. Use it headless, as a pure system of record, connect the agentic frameworks your team already runs, or let your own models operate the platform the way a human user would."
>
> "MCP-native. Comprehensive coverage to read, write and operate Workable. Point Claude, ChatGPT or your own agent at it."

**Bảo mật/tuân thủ:** ISO 27001, 27017, SOC 2 Type II, SOC 3. GDPR, EEO, CCPA.

**Cách bạn tự kiểm chứng:**
1. Mở https://www.workable.com/
2. Hero section → chữ "AI" và "35.000+ teams"
3. Scroll xuống mục "AN OPEN PLATFORM" → "Bring your own AI"
4. Ctrl+F "14 tiêu chí" hoặc "14 criteria"
5. Để verify giá: scroll footer → "Pricing" (giá bắt đầu ~$149/tháng + per hire — trong thời gian search)

**Hiểu điều này:**
- Workable là **enterprise ATS đa ngành** chuẩn quốc tế — đối thủ tham chiếu, KHÔNG phải đối thủ trực tiếp cho SmartATS (vì giá + scope)
- Workable có **agentic AI** (Workable Agent) + **MCP-native** — đi xa hơn SmartATS về mặt AI
- Nhưng Workable **KHÔNG công bố**: nguồn điểm cụ thể (model nào), cơ chế fallback, PII protection ở mức kiểu dữ liệu
- Cách Workable dùng: 14 tiêu chí/JD được đánh giá, mỗi điểm có lý do giải thích → **SmartATS có thể học cấu trúc 14 tiêu chí này**

**Khoảng trống cho SmartATS:**

| Giới hạn Workable | Khoảng trống của ta |
|-------------------|---------------------|
| Giá cao (~$149+/mo) | Miễn phí, open source |
| Không có bản tiếng Việt chuẩn | Tiếng Việt native |
| Không tự host (SaaS) | Self-host qua Docker |
| Không công bố nguồn điểm/fallback | Công khai cả hai |
| Không PII compile-time | AnonymizedCv internal ctor |

**Điểm Workable mạnh — SmartATS nên học:**
- **Chấm theo 14 tiêu chí JD + lý do mỗi tiêu chí** — cấu trúc này mạnh hơn "1 summary + strengths + gaps". Có thể nâng cấp trong phase 2.
- **MCP-native** — ý tưởng để tương lai: nếu SmartATS hỗ trợ MCP, tổ chức có thể plug Claude/ChatGPT riêng vào. Phù hợp triết lý Ports & Adapters đã có. Ghi vào `future-work.md`.

---

### 1.4. Jobscan

**Nguồn chính thức (đã khảo 2026-12-13):**
- Homepage: https://www.jobscan.co/

**Quote nguyên văn:**
> "Jobscan AI phát hiện hệ thống theo dõi ứng viên trên mỗi tin tuyển dụng và điều chỉnh các đề xuất phù hợp với các quy tắc phân tích và trọng số xếp hạng cụ thể của hệ thống đó."
>
> **5 ưu tiên chấm điểm (theo thứ tự):**
> 1. Hard skills
> 2. Education (chỉ khi JD yêu cầu bằng cấp cao)
> 3. Job title
> 4. Soft skills
> 5. Other keywords
>
> "We recommend a match rate score of 75%."
>
> "There is such a thing as an over-optimized resume. The general rule is that a higher score is better, but it might not be possible to score above 75% without overstuffing your resume with keywords."

**Chỉ số marketing:** "3X more interviews", "99% of Fortune 500 use ATS".

**Cách bạn tự kiểm chứng:**
1. Mở https://www.jobscan.co/
2. Scroll xuống FAQs
3. Ctrl+F "five priorities" hoặc "năm ưu tiên" → tìm thứ tự 5 tiêu chí
4. Ctrl+F "75%" → tìm khuyến nghị threshold
5. Ctrl+F "over-optimized" → tìm cảnh báo nhồi keyword

**Hiểu điều này — quan trọng cho UC-05 (preview ứng viên):**
- Jobscan là sản phẩm **candidate-side thuần** — không có HR side
- **Priority order (5 tiêu chí)** là mô hình đơn giản mà có hiệu quả — SmartATS có thể học cho scoring
- **Threshold 75%** là ngưỡng chuẩn — SmartATS preview có thể dùng (hiển thị "Khuyến nghị nộp nếu ≥ 75%")
- **Cảnh báo "over-optimized"** là chi tiết tinh tế — nhắc ứng viên KHÔNG nhồi keyword giả

**Khoảng trống cho SmartATS:**

| Giới hạn Jobscan | Khoảng trống của ta |
|-------------------|---------------------|
| Chỉ candidate-side | 2-sided platform |
| Trả phí Premium (~$50/mo) | Miễn phí |
| Không có HR workflow | Full ATS |
| Không PII protection ở mức kiểu | AnonymizedCv |

**Điểm Jobscan mạnh — SmartATS nên học:**
- **Priority order 5 tiêu chí** → có thể cài vào `JobRequirementParser` và scoring weight
- **Threshold 75% recommendation** → hiển thị trong UI preview
- **Cảnh báo "over-optimized"** → warning khi điểm > 95% + keyword density cao bất thường

---

### 1.5. Ma trận so sánh (4 đối thủ × 12 tiêu chí)

| Tiêu chí | TopCV | ITviec | Workable | Jobscan | **SmartATS** |
|----------|:-----:|:------:|:--------:|:-------:|:------------:|
| Ứng viên xem % phù hợp trước khi nộp | (trả phí) | | | x | x (miễn phí) |
| HR nhận CV đã xếp hạng | x | x (trả phí) | x | | x |
| **Nhãn nguồn điểm công khai** | | | | | x **USP** |
| **PII compile-time** | | (ẩn liên hệ với HR) | (chỉ SOC2) | | x **USP** |
| **Fallback không mạng** | | | | | x **USP** |
| Sinh câu hỏi phỏng vấn theo CV+JD | | | (chat agent) | | x |
| Phục vụ fresher | x | (nguyên văn) | x | x | x (pilot) |
| Đa ngành | x | (chỉ IT) | x | x | x (Industry Pack) |
| Tiếng Việt native | x | x | (translated) | | x |
| Self-host | | | | | x **USP** |
| Open source | | | | | x **USP** |
| Miễn phí core features | | | | (freemium) | x |

x = có đầy đủ · = có hạn chế hoặc trả phí ·  = không có

### 1.6. Phân tích khoảng trống (sau khảo 4 đối thủ)

**4 USP của SmartATS chống chịu được cả 4 đối thủ:**
1. **PII compile-time** — không đối thủ nào có
2. **Nhãn nguồn điểm** — không đối thủ nào công khai
3. **Fallback 3 tầng không mạng** — không đối thủ nào công bố
4. **Self-host + open source + tiếng Việt + miễn phí** — không đối thủ nào có đủ 4

**3 bài học cụ thể nhập vào thiết kế** (x = đã làm sau khảo sát này):
1. x Từ Jobscan: ngưỡng 75% + cảnh báo over-optimized (FR-AI-01). Thứ tự 5 tiêu chí ưu tiên: chưa làm
2. Từ Workable: **14 tiêu chí JD** mỗi tiêu chí có lý do (future-work)
3. x Từ ITviec: hoạt động gần nhất của ứng viên (chỉ hiển thị). 5 tab trạng thái cho HR: chưa làm

**1 ý tưởng dài hạn (future-work.md):**
- **MCP-native** (từ Workable): tổ chức plug Claude/ChatGPT riêng vào SmartATS. Phù hợp với Ports & Adapters đã có.

---

## Chương 2 — Khảo sát người dùng (thứ cấp)

Nhóm không có HR để phỏng vấn sâu → dùng **3 loại bằng chứng** (theo khung ChatGPT gợi ý):
- **Thứ cấp**: Báo cáo đã công bố (JobsGO, Jobscan State, Huntr)
- **Định tính công khai**: Bài đăng Reddit, VnExpress, Znews
- **Sơ cấp**: Phiếu Google Form nhóm phát (Phụ lục A) — để phase sau

### 2.1. Báo cáo thứ cấp

| Mã | Nguồn | Phạm vi | Cỡ mẫu | Số liệu chính nhập vào thiết kế |
|----|-------|---------|--------|----------------------------------|
| SRC-01 | JobsGO 2025-2026 (employer.jobsgo.vn) | VN đa ngành | 700 DN+NLĐ (04/11-09/12/2025) | 16.7% ứng viên gặp "yêu cầu vượt năng lực"; 12.9% khó tối ưu CV; 84.8% NTD "thiếu ứng viên kỹ năng phù hợp"; 23% NTD "mất nhiều thời gian sàng lọc" |
| SRC-02 | Jobscan State of the Job Search 2025 | Quốc tế đa ngành | 442 job seeker (02/2025) | 30% "khó tìm việc phù hợp với kỹ năng"; 26% "mất nhiều thời gian điều chỉnh CV theo vị trí"; 24% "lo ngại CV tương thích ATS" |
| SRC-03 | Huntr Q3/2026 Job Search Trends (api.huntr.co) | Quốc tế đa ngành | 329 job seeker (10/2026, 71% US) | 64% "điều chỉnh CV cho hầu hết lần ứng tuyển"; **37% "không biết sửa gì trong CV"**; 79% "ưu tiên 20 hồ sơ tailored hơn 100 giống nhau" |
| SRC-04 | TopCV Recruitment Market Report 2025-2026 | VN đa ngành | Không công bố N | 89.9% NTD cho rằng CV nên cập nhật ngay vs chỉ 55.7% NLĐ đồng thuận (chênh lệch 34 điểm) |

**Số liệu then chốt 37% "không biết sửa gì trong CV"** (Huntr) → **chính xác là vấn đề UC-05 (preview) giải quyết**.

**Cách bạn tự kiểm chứng:**
- JobsGO: search "jobsgo báo cáo thị trường 2025 2026 pdf" → tải PDF công khai
- Jobscan: https://www.jobscan.co/blog/state-of-the-job-search-2025/
- Huntr: https://huntr.co/blog hoặc search "huntr Q3 2026 report"
- TopCV Report: https://insights.topcv.vn/recruitment-report-2025-2026 (có bản tiếng Anh)

**Cảnh báo bias — ghi vào README khi dùng:**
- Jobscan: mẫu từ email subscriber của Jobscan → thiên lệch "người đã quan tâm ATS"
- Huntr: 71% người ở Mỹ → không đại diện cho VN
- Dùng để **minh họa + phát hiện chủ đề**, không dùng để **tính tỷ lệ cho sinh viên VN**

### 2.2. Bằng chứng định tính công khai

| Mã | Nguồn | Nội dung |
|----|-------|----------|
| SRC-05 | Reddit r/jobs "What resume tailoring tool actually optimizes for job postings?" | "Điều chỉnh CV thủ công mất ~40 phút mà không biết sửa gì"; "phân tích gap hữu ích hơn con số 72%" |
| SRC-06 | VnExpress "Khó tìm việc vì bị AI chặn cửa" | Ứng viên bị AI reject mà không biết lý do; CV không được trích xuất đúng |
| SRC-07 | Znews "80% CV ứng tuyển rập khuôn AI" | NTD cảnh báo CV AI-generated tô vẽ sai kỹ năng |

**Hiểu điều này — nhập trực tiếp vào thiết kế:**
- SRC-05: **phân tích gap > điểm số** → UC-05 phải có strengths + gaps, không chỉ score
- SRC-06: **CV trích xuất sai** → SmartATS phải có cơ chế fallback (Keyword) khi parser miss; UI phải cho ứng viên xem lại CV đã parse
- SRC-07: **CV AI-generated rủi ro** → Prompt SmartATS phải "không tự sinh kỹ năng không có trong CV" (đã có trong `scoring-v1.txt`)

### 2.3. Phiếu khảo sát sơ cấp (template sẵn sàng phát)

Ở **Phụ lục A**: 10 câu ứng viên (U1–U10) + 10 câu HR (H1–H10). Kế hoạch phát:
- Tuần 1 (sau duyệt brief): mở Google Form
- Tuần 2-3: thu phiếu (mục tiêu ≥ 30 ứng viên + ≥ 5 HR)
- Tuần 4: đổ số thật vào **Phụ lục A.4** thay dấu "…"

Phiếu không thu PII (họ tên, email, SĐT).

---

## Chương 3 — Khảo sát pháp lý

### 3.1. Nghị định 356/2025/NĐ-CP (hiệu lực 01/01/2026)

**Nguồn chính thức (đã khảo 2026-12-13):**
- Toàn văn: https://thuvienphapluat.vn/van-ban/Quyen-dan-su/Nghi-dinh-356-2025-ND-CP-huong-dan-Luat-Bao-ve-du-lieu-ca-nhan-687428.aspx
- Phân tích EY: https://www.ey.com/vi_vn/technical/tax/tax-and-law-updates/nghi-dinh-so-356-2025-nd-cp...
- Phân tích PwC: https://www.pwc.com/vn/vn/publications/legal-news-brief/20260128-new-rules-personal-data-protection.html

**Key facts (đã verify qua 3+ nguồn):**
- **Hiệu lực:** 01/01/2026
- **Thay thế hoàn toàn** Nghị định 13/2023/NĐ-CP
- **Cấu trúc:** 5 Chương, 42 Điều
- **Điểm mới then chốt cho SmartATS:**
 - Điều 3, 4: Mở rộng danh mục dữ liệu cá nhân nhạy cảm (tài khoản số, sinh trắc học, lịch sử giao dịch)
 - Điều 5: Siết thời hạn thực hiện quyền của chủ thể dữ liệu
 - Điều 10: **Khung pháp lý cho AI xử lý dữ liệu cá nhân** — tổ chức xử lý DLCN phải có Giấy chứng nhận đủ điều kiện kinh doanh do Bộ Công an cấp
 - Điều 13: **Bắt buộc bổ nhiệm DPO** (Data Protection Officer) trình độ Cao đẳng trở lên

### 3.2. Nghị định 330/2026/NĐ-CP (ban hành 19/08/2026)

**Nguồn:** https://www.ey.com/content/dam/ey-unified-site/ey-com/vi-vn/technical/tax/documents/ey-vn-decree-330-providing-sanctions-for-personal-data-protection.pdf

**Key facts:**
- Quy định **xử phạt vi phạm hành chính** an ninh mạng + bảo vệ DLCN
- Khung pháp lý VN đồng bộ: Luật BVDLCN → NĐ 356 (hướng dẫn tuân thủ) → NĐ 330 (chế tài xử phạt)

### 3.3. Cách SmartATS đáp ứng NĐ 356/2025

| Yêu cầu NĐ 356/2025 | Giải pháp SmartATS | Điều ánh xạ |
|---------------------|---------------------|-------------|
| Dữ liệu cá nhân nhạy cảm: họ tên, SĐT, địa chỉ, học vấn | `SimpleAnonymizer` regex tách các trường này | Điều 3-4 |
| AI xử lý DLCN phải có cơ chế bảo vệ | `AnonymizedCv` compile-time: CV phải ẩn danh TRƯỚC khi vào port | Điều 10 |
| Chủ thể dữ liệu có quyền xóa | UC-12: `POST /api/me/delete` — xoá nội dung cá nhân, giữ dòng lịch sử (docs/use-cases.md) | Điều 5 |
| Trách nhiệm bảo vệ dữ liệu khi gửi ra bên thứ 3 (OpenAI) | PII bị regex strip + log không chứa CV text | Điều 10 |

**Điểm SmartATS CHƯA đáp ứng:**
- x Đã có UC-12: ứng viên tự xoá tài khoản và dữ liệu cá nhân (NĐ 356 Điều 5)
- Nếu SmartATS deploy thương mại, cần DPO (Điều 13)
- Chưa nói rõ trong README về cơ chế tuân thủ

**Cách bạn tự kiểm chứng NĐ 356:**
1. Mở https://thuvienphapluat.vn/van-ban/Quyen-dan-su/Nghi-dinh-356-2025-ND-CP...
2. Xem "Ngày ban hành: 31/12/2025", "Ngày hiệu lực: 01/01/2026"
3. Ctrl+F "Điều 10" → đọc quy định AI
4. Ctrl+F "Điều 13" → đọc yêu cầu DPO
5. Cross-check với báo cáo PwC/EY (2 công ty luật quốc tế viết cùng kết luận)

**Hiểu điều này — quan trọng:**
- NĐ 356/2025 **đã có hiệu lực ~11 tháng** rồi (tính đến 2026-12-13) — mọi doanh nghiệp VN đã phải tuân thủ
- SmartATS hiện tại là **đồ án học**, không thương mại → không cần DPO hay giấy phép
- Nhưng **README phải cite NĐ 356/2025** — không cite NĐ 13/2023 (đã hết hiệu lực) — nếu không sẽ bị bắt lỗi khi phản biện
- Giải pháp `AnonymizedCv` compile-time là **cực kỳ phù hợp** với tinh thần Điều 10 NĐ 356 — có thể dùng làm điểm nhấn khi bảo vệ

---

## Chương 4 — Tổng hợp nhu cầu (traceability)

Mỗi nhu cầu → bằng chứng → quyết định thiết kế.

| Mã | Nhu cầu | Bằng chứng | Quyết định thiết kế SmartATS |
|----|---------|------------|------------------------------|
| NC-01 | Ứng viên muốn biết CV khớp JD bao nhiêu trước khi nộp | SRC-02 (30% khó tìm phù hợp), SRC-03 (37% không biết sửa gì), SRC-05 (Reddit), 1.4 (Jobscan làm đúng điều này) | UC-05 Preview % phù hợp |
| NC-02 | Ứng viên muốn biết CỤ THỂ phải sửa gì, không chỉ điểm số | SRC-05 (Reddit), 1.4 (Jobscan "see your missing skills") | Response có `strengths` + `gaps` + lý do |
| NC-03 | Ứng viên lo CV bị gửi ra model AI khi chưa ẩn danh | 3.1 (NĐ 356 Điều 10), SRC-06 (VnExpress rủi ro AI) | AnonymizedCv compile-time (USP #1) |
| NC-04 | HR mất nhiều thời gian sàng lọc CV | SRC-01 (23% NTD), 1.3 (Workable 14 tiêu chí), 1.2 (ITviec AI Match) | Sàng lọc hàng loạt qua queue (ADR-2) |
| NC-05 | HR cần biết lý do mỗi điểm, không chỉ con số | SRC-05 (Reddit "gap > score"), 1.3 (Workable "lý do giải thích"), 1.2 (ITviec "3 lý do") | Response có `summary` + `strengths` + `gaps` |
| NC-06 | HR cần phân biệt điểm từ AI/Embedding/Keyword vì 3 thang không so được | Chưa đối thủ nào có → **USP SmartATS** | Nhãn `adapter_used` công khai (USP #2) |
| NC-07 | Hệ thống phải chạy khi OpenAI lỗi/hết quota | Chưa đối thủ nào công bố → **USP SmartATS** | Fallback 3 tầng, Keyword không cần mạng (USP #3) |
| NC-08 | Fresher/junior cần ATS hỗ trợ (ITviec từ chối phục vụ) | 1.2 nguyên văn "AI Match không áp dụng fresher" | **Pilot IT fresher — lý do SmartATS tồn tại** |
| NC-09 | Tổ chức muốn tự host vì sợ gửi CV ra SaaS | SRC-06 (VnExpress), 3.1 (NĐ 356) | Docker Compose, open source (USP #4) |
| NC-10 | Hệ thống mở rộng ngành khác mà không đổi code lõi | Brief v0.2 §3.3 (Industry Pack) | Vocabulary + prompt pluggable |
| NC-11 | HR muốn biết ứng viên còn đang tìm việc | 1.2 (ITviec "active 30 ngày") | x Đã làm: "Hoạt động gần nhất" trên hồ sơ (HR). **Chỉ hiển thị, không đưa vào thứ tự xếp hạng** — thứ tự chỉ theo điểm AI có nhãn nguồn |
| NC-12 | Ứng viên có quyền xóa dữ liệu | 3.1 (NĐ 356 Điều 5) | x Đã làm: UC-12 "Xoá tài khoản và dữ liệu cá nhân" |

**Hai NC phát sinh từ khảo sát v2 đã được hiện thực** (NC-11, NC-12). Thêm hai thay đổi khác cũng
đến từ khảo sát này: hướng dẫn đọc điểm cho ứng viên (ngưỡng 75 + cảnh báo nhồi từ khoá, học từ
Jobscan — NC-01/NC-02) và Industry Pack (ADR-4, theo định vị brief v0.2).

---

## Chương 5 — Danh sách nguồn (bibliography)

| Mã | Loại | Nguồn | URL | Ngày truy cập | Dùng cho |
|----|------|-------|-----|----------------|----------|
| SRC-01 | Báo cáo VN | JobsGO 2025-2026 | employer.jobsgo.vn | (chưa truy cập trực tiếp) | 2.1 nhu cầu HR + ứng viên VN |
| SRC-02 | Báo cáo quốc tế | Jobscan State of Job Search 2025 | jobscan.co/blog | (chưa truy cập trực tiếp) | 2.1 khó khăn tối ưu CV |
| SRC-03 | Báo cáo quốc tế | Huntr Q3/2026 | api.huntr.co | (chưa truy cập trực tiếp) | 2.1 "không biết sửa gì" |
| SRC-04 | Báo cáo VN | TopCV Recruitment Market Report 2025-2026 | insights.topcv.vn | 2026-12-08 | 2.1 bối cảnh VN |
| SRC-05 | Reddit | r/jobs resume tailoring threads | reddit.com | (ChatGPT research 2026-12-08) | 2.2 trải nghiệm ứng viên |
| SRC-06 | Báo chí VN | VnExpress "Khó tìm việc vì bị AI chặn cửa" | vnexpress.net | (ChatGPT research 2026-12-08) | 2.2 case rủi ro AI |
| SRC-07 | Báo chí VN | Znews "80% CV ứng tuyển rập khuôn AI" | znews.vn | (ChatGPT research 2026-12-08) | 2.2 rủi ro CV AI-generated |
| SRC-08 | Đối thủ | TopCV + Toppy AI | tuyendung.topcv.vn | 2026-12-08 | 1.1 |
| SRC-09 | Đối thủ | ITviec AI Match | itviec.com/blog/ai-match-gioi-thieu | 2026-12-08 | 1.2 |
| SRC-10 | Đối thủ | Workable | workable.com | 2026-12-13 | 1.3 |
| SRC-11 | Đối thủ | Jobscan | jobscan.co | 2026-12-13 | 1.4 |
| SRC-12 | Pháp lý VN | Nghị định 356/2025/NĐ-CP | thuvienphapluat.vn | 2026-12-13 | 3.1 |
| SRC-13 | Pháp lý VN | Nghị định 330/2026/NĐ-CP | thuvienphapluat.vn + EY | 2026-12-13 | 3.2 |
| SRC-14 | Pháp lý VN (phân tích) | EY Vietnam Legal Alert March 2026 | ey.com | 2026-12-13 | 3.1 |
| SRC-15 | Pháp lý VN (phân tích) | PwC Vietnam Legal Brief 2026 | pwc.com | 2026-12-13 | 3.1 |

**Ghi chú:** SRC-01, SRC-02, SRC-03, SRC-05, SRC-06, SRC-07 chưa được tải/truy cập trực tiếp trong session này — thông tin lấy từ ChatGPT research share (2026-12-08). Trước khi đưa vào báo cáo cuối, **nhóm nên trực tiếp download/visit** để xác nhận số liệu + ghi ngày truy cập mới.

---

## Giới hạn nghiên cứu (không giấu)

1. **Không có HR phỏng vấn sâu** — Chương 2 dùng báo cáo thứ cấp 100%
2. **Jobscan + Huntr thiên lệch mẫu**: người tham gia đã quan tâm ATS → không đại diện chung
3. **Huntr 71% ở Mỹ** → không đại diện VN
4. **SRC-01 đến SRC-07 chưa verify trực tiếp** (chỉ có qua ChatGPT research) → phải download gốc trước khi nộp
5. **Chương 3 pháp lý**: nhóm là sinh viên IT, không phải luật sư — cần hỏi giảng viên hoặc luật sư nếu deploy thương mại
6. **Các USP chưa test với người dùng thực** — PII compile-time là mạnh về kỹ thuật, nhưng ứng viên có thực sự quan tâm không? Cần phiếu sơ cấp (câu U6, U7) verify

---

## Việc cần làm sau tài liệu này

1. **Nhóm review + duyệt** Chương 1-5 — lưu ý các dấu ở Chương 3 và giới hạn nghiên cứu
2. Phát **Google Form** từ phiếu ở Phụ lục A
3. **Tải trực tiếp** SRC-01 đến SRC-07 → cập nhật ngày truy cập
4. Vẽ **sơ đồ luồng nghiệp vụ** (Bước 5) — As-Is 3 đối thủ (Jobscan + ITviec + Workable) + To-Be SmartATS
5. Đi vào **9 FR-XX-NN** (Bước 6)

---

## Phụ lục A — Phiếu khảo sát người dùng (soạn tuần 1, chưa thu kết quả)

### A.1. Phương pháp

| | Ứng viên | HR / nhà tuyển dụng |
|---|---|---|
| Hình thức | Phiếu trực tuyến (Google Form) | Phiếu trực tuyến + phỏng vấn ngắn 15 phút |
| Đối tượng | Sinh viên năm 3–4 và người đi làm ≤ 3 năm, ưu tiên ngành IT | HR / trưởng nhóm có tham gia tuyển dụng |
| Cỡ mẫu mục tiêu | ≥ 30 phiếu | ≥ 5 phiếu, phỏng vấn 2–3 người |
| Kênh tiếp cận | Nhóm lớp, câu lạc bộ, mạng xã hội | Người quen ở công ty thực tập, giảng viên hướng dẫn doanh nghiệp |

Phiếu không thu họ tên, email hay số điện thoại — chỉ thu thông tin phục vụ phân tích.

### A.2. Phiếu khảo sát ứng viên

| # | Câu hỏi | Kiểu trả lời |
|---|---|---|
| U1 | Bạn đang là: sinh viên / mới tốt nghiệp (< 1 năm) / đã đi làm 1–3 năm / khác | Một lựa chọn |
| U2 | Bạn thường tìm việc ở đâu? (TopCV, ITviec, VietnamWorks, LinkedIn, Facebook, khác) | Nhiều lựa chọn |
| U3 | Bạn có giữ nhiều phiên bản CV cho các vị trí khác nhau không? (Không / 2 bản / ≥ 3 bản) | Một lựa chọn |
| U4 | Trước khi nộp, bạn có muốn biết CV phù hợp với tin bao nhiêu % không? | Thang 1–5 |
| U5 | Nếu hệ thống cho biết điểm phù hợp, bạn muốn thấy thêm gì? (Điểm mạnh, kỹ năng còn thiếu, gợi ý sửa CV, so với ứng viên khác) | Nhiều lựa chọn |
| U6 | Bạn có lo ngại khi CV (có họ tên, SĐT, địa chỉ) được gửi cho AI xử lý không? | Thang 1–5 |
| U7 | Nếu hệ thống tự ẩn thông tin cá nhân trước khi gửi AI, bạn có yên tâm hơn không? | Thang 1–5 |
| U8 | Sau khi nộp, bạn có thường biết hồ sơ đang ở bước nào không? (Luôn / Đôi khi / Hầu như không) | Một lựa chọn |
| U9 | Bạn muốn được báo kết quả qua kênh nào? (Email, trên web, Zalo/SMS) | Nhiều lựa chọn |
| U10 | Điều bạn khó chịu nhất khi ứng tuyển trực tuyến là gì? | Trả lời ngắn |

### A.3. Phiếu khảo sát HR

| # | Câu hỏi | Kiểu trả lời |
|---|---|---|
| H1 | Quy mô công ty (< 50 / 50–200 / 200–1000 / > 1000 người) | Một lựa chọn |
| H2 | Trung bình một tin tuyển dụng nhận bao nhiêu hồ sơ? (< 20 / 20–100 / 100–300 / > 300) | Một lựa chọn |
| H3 | Bạn mất bao lâu để lọc sơ bộ một hồ sơ? (< 1 / 1–3 / 3–5 / > 5 phút) | Một lựa chọn |
| H4 | Công ty đang dùng công cụ gì để quản lý ứng viên? (Excel/Sheet, email, phần mềm ATS, cổng việc làm) | Nhiều lựa chọn |
| H5 | Bạn có tin một điểm phù hợp do AI chấm để xếp hạng hồ sơ không? | Thang 1–5 |
| H6 | Điều kiện để bạn tin điểm đó? (Thấy lý do chấm, biết điểm do AI hay do đếm từ khoá, được xem CV gốc, khác) | Nhiều lựa chọn |
| H7 | Khi AI chưa chấm được một hồ sơ, bạn muốn hệ thống làm gì? (Ẩn hồ sơ / Vẫn hiện ở cuối / Chặn thao tác đến khi chấm xong) | Một lựa chọn |
| H8 | Bạn có tự soạn câu hỏi phỏng vấn riêng cho từng ứng viên không? (Luôn / Đôi khi / Dùng bộ câu cố định) | Một lựa chọn |
| H9 | Một bộ câu hỏi gợi ý từ CV + mô tả công việc có giúp bạn không? | Thang 1–5 |
| H10 | Công ty có quy định gì về việc gửi dữ liệu ứng viên cho dịch vụ AI bên ngoài? | Trả lời ngắn |

Câu hỏi phỏng vấn sâu (HR): mô tả một lần tuyển gần nhất từ lúc đăng tin tới lúc nhận người;
bước nào tốn thời gian nhất; từng bỏ sót ứng viên tốt vì quá nhiều hồ sơ chưa.

### A.4. Kết quả tổng hợp

> **Điền sau khi đóng phiếu.** Ghi số phiếu thực tế, tỉ lệ cho từng lựa chọn, và đính kèm file
> xuất từ Google Form (`docs/khao-sat/` hoặc link Google Drive). Không điền số ước đoán.

| Chỉ số | Ứng viên | HR |
|---|---|---|
| Số phiếu thu được | … | … |
| Số người phỏng vấn sâu | — | … |

| Câu hỏi then chốt | Kết quả | Ảnh hưởng tới thiết kế |
|---|---|---|
| U3 — giữ nhiều CV | …% giữ từ 2 bản trở lên | Quyết định cho phép **nhiều CV / ứng viên** |
| U4 — muốn biết % phù hợp trước khi nộp | Điểm TB …/5 | Use case UC-05 (xem độ phù hợp) |
| U6, U7 — lo ngại AI đọc CV / yên tâm khi ẩn danh | …/5 → …/5 | Ẩn danh bắt buộc (ADR-3) |
| U8 — biết hồ sơ đang ở bước nào | …% "hầu như không" | Thanh trạng thái cho ứng viên (UV-5) |
| H2, H3 — số hồ sơ × thời gian lọc | … hồ sơ × … phút | Sàng lọc hàng loạt chạy nền (ADR-2) |
| H5, H6 — điều kiện tin điểm AI | …% cần thấy lý do, …% cần biết nguồn | Lý do chấm + **nhãn nguồn điểm** |
| H7 — hồ sơ AI chưa chấm | …% chọn "vẫn hiện ở cuối" | Quy tắc RB9 |
| H9 — câu hỏi gợi ý | Điểm TB …/5 | Use case gợi ý câu hỏi phỏng vấn |
| H10 — quy định gửi dữ liệu cho AI | … | Hạn mức + ẩn danh + chạy được không cần AI |

**Kết luận:** *(2–4 câu, viết sau khi có số liệu: giả thuyết nào được xác nhận, giả thuyết nào
không, nhóm điều chỉnh phạm vi thế nào.)*

---


---

## Phụ lục B — Khảo sát công nghệ (bản tuần 1, giữ nguyên)

Ràng buộc chung: 4 sinh viên, 10 tuần, máy cá nhân 8 GB RAM, ngân sách AI 20–30 USD cả kỳ
(RB1, RB2, RB4 trong [`architecture.md`](architecture.md)).

| Hạng mục | Phương án đã cân nhắc | **Chọn** | Lý do chính |
|---|---|---|---|
| Kiến trúc | Microservices · Monolith một khối · Modular Monolith | **Modular Monolith** + Clean Architecture | Đủ ranh giới module để làm song song và kiểm thử, không tốn công vận hành nhiều service (ADR-1) |
| Backend | Node.js (NestJS) · Java Spring Boot · ASP.NET Core | **ASP.NET Core 10** | Cả nhóm đã học C#; .NET 10 là bản hỗ trợ dài hạn tới 11/2028, .NET 8 hết hỗ trợ đúng lúc kết thúc học phần |
| Cơ sở dữ liệu | SQL Server · MySQL · SQLite · PostgreSQL | **PostgreSQL 16** | Schema tách module, partial unique index (một CV mặc định), image ~80 MB; SQL Server cần ~2 GB RAM riêng |
| Hàng đợi | Gọi AI đồng bộ · Hangfire/Quartz trong tiến trình · RabbitMQ/Kafka · Redis | **Redis** + Worker riêng | Lô 200–300 CV không thể chờ trong một request; Redis nhẹ, lưu xuống đĩa; RabbitMQ/Kafka thừa so với nhu cầu (ADR-2) |
| Giao diện | React/Angular (SPA) · Razor Pages · Blazor Server | **Blazor Server** | Một ngôn ngữ (C#) cho cả nhóm; không cần build JS riêng; dự phòng bằng Swagger UI |
| AI chấm điểm | Chỉ dùng LLM · Chỉ so khớp từ khoá · Nhiều tầng | **OpenAI → Embedding → Từ khoá** | Luôn có điểm kể cả khi mất mạng/hết tiền; mỗi tầng ghi rõ nguồn (ADR-3) |
| Nhà cung cấp LLM | Gemini · LLM chạy máy (Ollama) · OpenAI | **OpenAI `gpt-4o-mini`** | Chi phí thấp, hỗ trợ JSON có cấu trúc; LLM chạy máy vượt RAM; đổi nhà cung cấp chỉ cần thêm adapter |
| Email | Gửi thật từ đầu · MailHog khi dev | **SMTP + MailHog** | Dev không gửi thư ra Internet; đổi sang SMTP thật bằng cấu hình |
| Triển khai | Cài tay từng dịch vụ · Kubernetes · Docker Compose | **Docker Compose** | Một lệnh dựng 6 dịch vụ; giảng viên chạy lại được |
| Kiểm thử | Chỉ unit test · thêm test kiến trúc + PostgreSQL thật | **Unit + ArchitectureTests + Integration (Postgres thật trên CI)** | Ranh giới kiến trúc được kiểm tự động; lỗi SQL/ràng buộc chỉ lộ trên database thật |

Chi tiết từng quyết định và đánh đổi: [`architecture.md`](architecture.md) mục 2–3,
[`ai-integration.md`](ai-integration.md), [`database-design.md`](database-design.md).

---

