# Khảo sát chi tiết sản phẩm có sẵn

> Bổ sung cho §2.3 `khao-sat.md` · Tra cứu 23/12/2026
> Mục đích: nghiên cứu kỹ từng sản phẩm — làm gì, làm thế nào, công nghệ gì — để hiểu rõ
> thị trường trước khi so sánh với SmartATS.
>
> **Quy ước:** ✅ = đã đọc trang nguồn gốc, link kèm theo | 🔍 = cần bạn tự mở trình duyệt check |
> ⚠️ = thông tin từ bên thứ ba (chưa đối chiếu nguồn gốc)
>
> **Mỗi dòng thông tin đều có link** — nếu dòng nào không có link tức là chưa kiểm chứng,
> cần đánh dấu 🔍 và bạn tự check.

---

## 1. Jobscan — Công cụ cho ứng viên

**URL:** https://www.jobscan.co

### 1.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| Resume Scanner | Dán CV + JD → cho Match Rate 0–100% với mục tiêu ≥ 75% | ✅ [jobscan.co/resume-score](https://www.jobscan.co/resume-score) |
| 5 tiêu chí chấm | ATS Readability, Keywords & Skills, Content Strength, Job Match, Formatting — 30+ kiểm tra | ✅ [jobscan.co/resume-score](https://www.jobscan.co/resume-score) |
| AI Optimize | Nhận gợi ý sửa CV theo AI, tạo bullet point, viết cover letter | ✅ [jobscan.co/blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Resume Builder | Template thân thiện ATS + AI tạo summary | ✅ [jobscan.co/blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Job Tracker | Bảng theo dõi: Saved → Applied → Interview → Offer → Rejected | ✅ [jobscan.co/blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| LinkedIn Optimizer | Tối ưu hồ sơ LinkedIn | ✅ [jobscan.co/blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Chrome Extension | Quét từ LinkedIn, Indeed, Glassdoor | ✅ [jobscan.co/blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |

### 1.2 Làm thế nào (thuật toán)

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Phương pháp chính | So khớp từ khoá có trọng số (keyword matching). Ưu tiên: kỹ năng cứng > học vị (chỉ khi JD đòi bằng cao) > chức danh > kỹ năng mềm > từ khoá khác | ✅ [jobscan.co/resume-score — FAQ "How is the match rate calculated?"](https://www.jobscan.co/resume-score) |
| Không tính vào điểm | Số từ (word count) và số liệu thành tích (measurable results) — chỉ hiện gợi ý, không ảnh hưởng Match Rate | ✅ [jobscan.co/resume-score — FAQ](https://www.jobscan.co/resume-score) |
| Predicted skills | Dùng machine learning từ hàng triệu CV + JD để gợi ý kỹ năng liên quan, nhưng **không ảnh hưởng điểm** | ✅ [jobscan.co/blog/use-jobscan… — mục "Predicted skills"](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| AI Optimize engine | Tuyên bố dùng "an expertly trained version GPT-4" | ✅ [jobscan.co/blog/use-jobscan… — mục "AI Optimize"](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Bản chất Match Rate | Jobscan **tự nói rõ**: "a Jobscan visualization tool, not a score assigned by the employer's ATS" — tức là điểm chỉ mang tính minh hoạ | ✅ [jobscan.co/resume-score — FAQ "Is the match rate an ATS score?"](https://www.jobscan.co/resume-score) |
| Scanner mô phỏng ATS | "the scanner mimics popular ATS behavior" | ✅ [jobscan.co/blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |

### 1.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Chấm điểm | Keyword matching có trọng số (rule-based, không phải AI) | ✅ [resume-score FAQ](https://www.jobscan.co/resume-score) — liệt kê inputs: hard skills, education, job title, soft skills, other keywords |
| Gợi ý AI | "expertly trained version GPT-4" (tuyên bố của Jobscan, chưa kiểm chứng độc lập) | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Predicted skills | Machine learning trên dataset CV+JD (không nêu model cụ thể) | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Nền tảng | Web app + Chrome extension | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |

### 1.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Free tier | Tạo Match Rate + report cơ bản, giới hạn số lần/tháng | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) — "limited monthly match-rate calculations" |
| Premium | 7 ngày dùng thử, trả phí tháng/quý. Cần Premium để dùng AI Optimize | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Giá cụ thể | Không có trên 3 trang đã đọc | 🔍 cần check https://www.jobscan.co/pricing |

### 1.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| Chỉ phục vụ **ứng viên**, không nối với quy trình HR | ✅ [resume-score](https://www.jobscan.co/resume-score) — không có tính năng HR nào trên trang |
| Thuật toán chấm **không công khai** công thức/trọng số cụ thể | ✅ [resume-score FAQ](https://www.jobscan.co/resume-score) — chỉ liệt kê inputs, không nêu weights |
| Formatting check chỉ chạy được với file upload, không với text dán | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) |
| Số liệu "3.5x interview rate" do Jobscan tự công bố | ✅ [blog/use-jobscan…](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) — Jobscan tự claim, chưa kiểm chứng |

### 1.6 🔍 Bạn tự kiểm tra

1. Mở https://www.jobscan.co/resume-score
2. Dán 1 CV + 1 JD (IT) → xem Match Rate và danh sách từ khoá thiếu
3. Chụp màn hình kết quả → lưu vào `docs/khao-sat/jobscan-screenshot.png`
4. Ghi nhận: có nhãn nguồn không? Có giải thích vì sao thiếu không? Có cho HR thấy không?
5. Check giá tại https://www.jobscan.co/pricing

---

## 2. TopCV — Cổng việc làm VN

**URL:** https://www.topcv.vn

### 2.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| Nền tảng tuyển dụng | 10M+ hồ sơ, 540K+ nhà tuyển dụng, 200K+ doanh nghiệp hàng đầu | ✅ [insights.topcv.vn — Recruitment Report 2025–2026](https://insights.topcv.vn/recruitment-report-2025-2026-eng) |
| Hệ sinh thái 5 sản phẩm | TopCV.vn, TopCV Pro, TestCenter.vn, HappyTime.vn, SHiring.ai | ✅ [insights.topcv.vn — cùng report](https://insights.topcv.vn/recruitment-report-2025-2026-eng) |
| Đánh giá mức độ phù hợp | Cho ứng viên xem mức phù hợp hồ sơ–tin tuyển dụng, kết quả hiện sau khi thanh toán | 🔍 nguồn gốc: [topcv.vn/dieu-kien-giao-dich-chung](https://www.topcv.vn/dieu-kien-giao-dich-chung) — **trang này chặn bot, cần bạn mở trình duyệt check** |
| AI đã phổ biến ở VN | 61.2% doanh nghiệp trong khảo sát đã ứng dụng AI vận hành | ✅ [insights.topcv.vn — cùng report](https://insights.topcv.vn/recruitment-report-2025-2026-eng) |

### 2.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Thuật toán | **Không công bố.** Report không mô tả thuật toán chấm điểm CV | ✅ [insights.topcv.vn](https://insights.topcv.vn/recruitment-report-2025-2026-eng) — đã đọc toàn bộ, không có mục thuật toán |
| Trả phí xem | Ứng viên phải thanh toán mới xem kết quả đánh giá | 🔍 [topcv.vn/dieu-kien-giao-dich-chung](https://www.topcv.vn/dieu-kien-giao-dich-chung) — **bạn cần mở check** |
| Report bị gated | NTD trên Tuyendung.topcv.vn cần đơn hàng ≥ 2.550.000 VNĐ (từ 29/12/2025) mới nhận report | ✅ [insights.topcv.vn](https://insights.topcv.vn/recruitment-report-2025-2026-eng) |

### 2.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Thuật toán chấm | Không công bố | ✅ đã đọc hết report — không tìm thấy |
| Nền tảng | Web | 🔍 tự kiểm tra |

### 2.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Ứng viên | Miễn phí đăng CV, **trả phí xem đánh giá mức độ phù hợp** | 🔍 [topcv.vn/dieu-kien-giao-dich-chung](https://www.topcv.vn/dieu-kien-giao-dich-chung) |
| Nhà tuyển dụng | Mua gói tin tuyển dụng | 🔍 cùng nguồn |

### 2.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| Sinh viên phải trả tiền mới biết mình phù hợp bao nhiêu | 🔍 [topcv.vn/dieu-kien-giao-dich-chung](https://www.topcv.vn/dieu-kien-giao-dich-chung) |
| Không công bố cách chấm → không minh bạch | ✅ [insights.topcv.vn](https://insights.topcv.vn/recruitment-report-2025-2026-eng) — đã đọc, không có |
| Chỉ hoạt động trong hệ sinh thái TopCV | 🔍 tự kiểm tra |

### 2.6 🔍 Bạn tự kiểm tra

1. Mở https://www.topcv.vn → đăng nhập tài khoản ứng viên
2. Tìm 1 tin IT → xem có nút "Xem mức độ phù hợp" hoặc tương tự không
3. Thử bấm → ghi nhận: miễn phí hay trả phí? Hiện gì?
4. Mở https://www.topcv.vn/dieu-kien-giao-dich-chung → tìm mục về dịch vụ AI/đánh giá
5. Chụp màn hình → lưu `docs/khao-sat/topcv-screenshot.png`

---

## 3. ITviec AI Match — Cổng việc làm IT VN

**URL:** https://itviec.com

### 3.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| AI Match / Smart Scoring | Cho nhà tuyển dụng thấy điểm + 3 lý do phù hợp | 🔍 [itviec.com/blog/ai-match-gioi-thieu](https://itviec.com/blog/ai-match-gioi-thieu/) — **chặn bot (403), bạn cần mở trình duyệt** |
| Bảo vệ thông tin liên hệ | NTD xem nội dung CV nhưng chỉ có SĐT/email khi UV đồng ý | 🔍 cùng nguồn |
| Không cho fresher | Không áp dụng cho vị trí fresher | 🔍 cùng nguồn |

### 3.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Thuật toán | **Không rõ.** Trang bị chặn bot, chưa đọc được | 🔍 [itviec.com/blog/ai-match-gioi-thieu](https://itviec.com/blog/ai-match-gioi-thieu/) |
| Output | Điểm + 3 lý do (chưa xác nhận format cụ thể) | 🔍 cùng nguồn |
| Mô hình AI | Không nêu | 🔍 cùng nguồn |

### 3.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Thuật toán | Chưa biết — trang bị chặn | 🔍 bạn cần mở trình duyệt |
| Output | Điểm + 3 lý do | 🔍 |
| Nền tảng | Web | 🔍 |

### 3.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Chỉ NTD thấy điểm | Cần gói tin cao cấp | 🔍 [itviec.com/blog/ai-match-gioi-thieu](https://itviec.com/blog/ai-match-gioi-thieu/) |
| Không cho fresher | Vị trí fresher không có AI Match | 🔍 cùng nguồn |
| UV không thấy điểm | Chỉ được bảo vệ thông tin liên hệ | 🔍 cùng nguồn |

### 3.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| Một phía: chỉ HR thấy điểm | 🔍 bạn cần check |
| Không cho fresher | 🔍 bạn cần check |
| Thuật toán không minh bạch | 🔍 bạn cần check |

### 3.6 🔍 Bạn tự kiểm tra

1. Mở https://itviec.com/blog/ai-match-gioi-thieu/ trên trình duyệt
2. Đọc: AI Match hoạt động thế nào? Điểm hiện cho ai? Có nói dùng AI gì?
3. Nếu có tài khoản NTD: xem thử giao diện điểm AI Match
4. Chụp màn hình bài blog → lưu `docs/khao-sat/itviec-screenshot.png`
5. Ghi nhận vào bảng trên: thay 🔍 bằng ✅ hoặc ❌

---

## 4. VietnamWorks — Cổng việc làm VN

**URL:** https://www.vietnamworks.com

### 4.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| AI CV Review | Cho ứng viên xem tỷ lệ phù hợp hồ sơ–yêu cầu tin tuyển dụng | ⚠️ [bài Cake — "Công cụ AI chấm điểm CV"](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) (bài của Cake, ngày 12/03/2026, **không phải trang chính thức VietnamWorks**) |
| So sánh với ứng viên khác | So CV của bạn với các UV khác cùng ứng tuyển | ⚠️ [bài Cake — cùng bài](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) |
| Gợi ý chỉnh sửa | Có gợi ý sửa CV | ⚠️ [bài Cake — cùng bài](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) |

### 4.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Cách dùng | Tìm việc trên VietnamWorks → vào trang chi tiết tin → bấm "Xem đánh giá" → nhận phân tích CV | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) — mô tả: "dựa trên góc nhìn NTD và yêu cầu" |
| Thuật toán | **Không mô tả** ngoài "AI algorithms" chung chung | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) — FAQ chỉ nói "AI algorithms to flag spelling, grammar, formatting and compare with job requirements" |
| Upload CV riêng? | Không rõ — bài Cake không nói rõ có upload CV riêng hay dùng CV đã có trên VietnamWorks | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) |

**⚠️ Toàn bộ thông tin VietnamWorks ở đây lấy từ bài tổng hợp của Cake (bên thứ ba). Chưa đối chiếu trang chính thức VietnamWorks. Cần bạn check trực tiếp.**

### 4.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Thuật toán | "AI algorithms" — không chi tiết hơn | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) |
| Input | CV trên hệ thống + JD của tin | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) — suy luận từ flow "vào trang tin → bấm xem đánh giá" |
| Output | Tỷ lệ phù hợp + so sánh UV khác + gợi ý sửa | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) |

### 4.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Thuộc | Navigos Group | 🔍 bạn check trên trang VietnamWorks |
| Miễn phí hay trả phí | Chưa rõ | 🔍 bạn cần check |

### 4.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| Thông tin gián tiếp — chưa kiểm chứng trực tiếp | Mình đánh giá |
| Chỉ hoạt động trong hệ sinh thái VietnamWorks | 🔍 bạn check |
| Không rõ AI cụ thể | ⚠️ [bài Cake](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) |

### 4.6 🔍 Bạn tự kiểm tra

1. Mở https://www.vietnamworks.com → đăng nhập UV
2. Tìm 1 tin IT → xem có nút "Xem đánh giá" hay tương tự không
3. Bấm → ghi nhận: hiện gì? Miễn phí không? Có tỷ lệ % không? Có gợi ý sửa không?
4. Chụp màn hình → lưu `docs/khao-sat/vietnamworks-screenshot.png`
5. So sánh với mô tả trong bài Cake — đúng hay sai? Cập nhật ⚠️ → ✅ hoặc ❌

---

## 5. Workable — ATS thương mại quốc tế

**URL:** https://www.workable.com

### 5.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| AI Screening & Matching | Chấm CV theo JD, xếp hạng theo mức phù hợp | ✅ [Workable AI guide (25/08/2026)](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Candidate Sourcing | Tìm ứng viên từ "400M+ profiles" | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| AI Job Description Writer | Viết mô tả công việc + phát hiện ngôn ngữ thiên lệch ("flags potentially biased phrasing") | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Recruiter Assistant | Tóm tắt UV, soạn email liên hệ/từ chối, ghi chú phỏng vấn | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Interview Question Generator | Câu hỏi theo năng lực + tiêu chí chấm gợi ý | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Candidate Rediscovery | Tìm lại UV cũ phù hợp tin mới | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |

### 5.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Phương pháp matching | **Semantic matching** — hiểu đồng nghĩa, ví dụ "front-end developer" ≈ "build user interfaces" (không chỉ đếm từ khoá) | ✅ [Screening Assistant (26/06/2024, cập nhật 03/10/2024)](https://resources.workable.com/backstage-at-workable/screening-assistant) — nguyên văn ví dụ |
| Output cho HR | Match score + tóm tắt "why ranked" + danh sách yêu cầu match/thiếu | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) — "scores them against the job description and ranks them by fit… highlights the skills behind the score" |
| Hiển thị ở đâu | Trong pipeline view → HR dùng làm bộ lọc đầu tiên | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Vai trò HR | "fully in control" — AI chỉ là first-pass filter | ✅ [Screening Assistant](https://resources.workable.com/backstage-at-workable/screening-assistant) |
| Anti-bias | "does not use protected characteristics in scoring" | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Thang điểm | Không mô tả scale (không rõ 0–100 hay tier) | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) — đã đọc hết, không tìm thấy scale |

### 5.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Matching engine | "Advanced AI" + "semantic matching" — **không nêu tên model AI cụ thể** | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) + ✅ [Screening Assistant](https://resources.workable.com/backstage-at-workable/screening-assistant) — đọc cả hai, không tìm thấy tên model |
| Anonymization | **Không có anonymization thực sự.** Chỉ nói "does not use protected characteristics in scoring" và "flags biased phrasing" — nhưng dữ liệu gốc vẫn đến AI | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Compliance | GDPR + SOC 2 (tuyên bố của vendor) | ✅ [Screening Assistant](https://resources.workable.com/backstage-at-workable/screening-assistant) |
| AI tích hợp sẵn | "no add-on required" — AI có trong standard plans | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |

### 5.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Mô hình | SaaS thuê bao, AI tích hợp sẵn | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) — "available across its standard plans" |
| Dùng thử | 15 ngày free trial + demo | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) |
| Giá cụ thể | Không có trên 2 trang đã đọc | 🔍 cần check https://www.workable.com/pricing |

### 5.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| **Chỉ HR thấy điểm** — UV không biết | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) — toàn bộ tính năng AI hướng về recruiter |
| Mã nguồn đóng | ✅ hiển nhiên — SaaS thương mại |
| Không anonymize thực sự | ✅ [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) — chỉ "does not use protected characteristics" |
| Thuật toán hộp đen | ✅ đã đọc 2 trang — không nêu model |

### 5.6 🔍 Bạn tự kiểm tra

1. Mở https://www.workable.com/workable-ai → đọc trang marketing
2. Mở https://resources.workable.com/backstage-at-workable/screening-assistant → đọc ví dụ "front-end developer"
3. Check giá tại https://www.workable.com/pricing
4. Ghi nhận: HR thấy gì? UV thấy gì? Có anonymization không?

---

## 6. LinkedIn Hiring Assistant — ATS/sourcing thương mại

**URL:** https://business.linkedin.com/hire

### 6.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| AI Agent tuyển dụng | Tự xưng "the only AI agent for recruiters" | ✅ [LinkedIn AI transparency — Hire](https://business.linkedin.com/hire/ai-transparency/hire) |
| Tìm ứng viên | Recruiter nêu yêu cầu → AI tạo query → tìm trong "1+ billion members" | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |
| Đánh giá hồ sơ | So profile vs yêu cầu, chỉ ra tiêu chí có và thiếu ("which qualifications are found and which are missing") | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |
| AI-Assisted Search | Matching soft skills, xếp hạng | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — "Advanced AI-Assisted Search matches on soft skills" |
| AI-Assisted Messages | Soạn tin nhắn liên hệ UV dựa trên recruiter + candidate + job fields | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |
| Applicant Screening | Tự đánh giá khi đơn đến (Connected Projects: "evaluations as applications come in") | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |

### 6.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Bước 1: Query generation | Recruiter nêu vai trò + yêu cầu → AI chuyển thành truy vấn tìm kiếm | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) — "turns these into search queries" |
| Bước 2: Profile evaluation | AI đánh giá hồ sơ so yêu cầu, liệt kê tiêu chí có/thiếu | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — "evaluates candidates' profiles" |
| Bước 3: Ranking | Dùng "LinkedIn Recruiter's standard ranking mechanisms" | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — nguyên văn |
| Không tự quyết | "does not make autonomous or automatic decisions" + "does not make hiring or sourcing decisions" | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — nguyên văn |
| Không dùng dữ liệu nhạy cảm | "Does not require sensitive personal data and does not evaluate on name, age, gender, race, religion, disability" | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — nguyên văn |
| Chặn input nhạy cảm | "Inputs that try to elicit sensitive data are blocked" | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |
| Learning scope | "confined to the user and the specific role" — không lan ra user/vai trò khác | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |
| Có điểm số không? | **Không có điểm số rõ ràng.** Trang chỉ nói "shortlists and candidate matches", "ranking" — không mô tả numeric score | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — đã đọc hết, không tìm thấy score format |

### 6.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| OpenAI | Có nhắc nhưng: "does not feed into or modify underlying OpenAI models" — tức dữ liệu không quay lại train OpenAI | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) — nguyên văn |
| Fine-tuned models | Từ executive summary PDF: "LLM trên Azure OpenAI và mô hình mã nguồn mở tinh chỉnh, chia tác tử con: phân tích yêu cầu, tìm người, đánh giá, liên hệ" | ⚠️ [Executive Summary PDF](https://business.linkedin.com/content/dam/lem/business/en/hire/hiring-assistant/LTS-hiring-assistant-ES-v01.pdf) — PDF chặn đọc nội dung text, **bạn cần tải PDF về đọc xác nhận** |
| Dữ liệu | 1B+ hồ sơ LinkedIn | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) |
| Fairness | "per-model fairness reviews" | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) |
| ATS data storage | Lưu tại US LinkedIn-owned data centers, cần customer permission | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) |
| Compliance | Customer là data controller (LinkedIn Subscription Agreement) | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) |

### 6.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Loại hình | "NEW add-on" cho LinkedIn Recruiter | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) |
| Connected Projects | Cần license riêng "requires a Hiring Assistant license" | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |
| Giá | Không công bố trên trang transparency | ✅ đã đọc hết trang |
| Khách hàng | Chewy, Wipro, Jacobs, Teradata, Fabletics (trusted-by logos) | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) |

### 6.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| **Chỉ HR thấy** — UV không biết | ✅ [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) — toàn bộ hướng recruiter |
| Thuật toán không minh bạch ngoài "AI transparency" page | ✅ đã đọc — chỉ nêu nguyên tắc, không nêu model |
| Cần LinkedIn Recruiter license (đắt) | ✅ [cùng trang](https://business.linkedin.com/hire/ai-transparency/hire) — "add-on" |
| Chỉ hoạt động trong hệ sinh thái LinkedIn | ✅ hiển nhiên |

### 6.6 🔍 Bạn tự kiểm tra

1. Mở https://business.linkedin.com/hire/ai-transparency/hire → đọc kỹ toàn bộ
2. Tải PDF: https://business.linkedin.com/content/dam/lem/business/en/hire/hiring-assistant/LTS-hiring-assistant-ES-v01.pdf → đọc xem có nêu model AI cụ thể không
3. Chụp màn hình → lưu `docs/khao-sat/linkedin-screenshot.png`

---

## 7. Textkernel Search & Match — Động cơ B2B (API)

**URL:** https://developer.textkernel.com

### 7.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| Matching engine | So khớp theo hồ sơ (profile-based), không theo từ khoá | ✅ [Textkernel specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| 4 hướng matching | Resume↔Job, Resume↔Resume, Job↔Job | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — "Resume:Job, Job:Resume, Resume:Resume, Job:Job" |
| Điểm tuyệt đối 0–100 | "absolute scoring, where the best match is reported at its true score from 0-100" | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — nguyên văn |
| Điểm con theo nhóm | "scores broken out by category" + analysis messages | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| Hybrid search | "the only engine that allows hybrid Boolean/Semantic searches" (vendor claim) | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — nguyên văn |
| CV/JD Parser | Trích xuất cấu trúc, pair với Textkernel CV/Resume Parser + Job Parser | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |

### 7.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Input | CV/JD đã parse thành JSON/XML có cấu trúc | ✅ [specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — "Input is parsed documents in JSON or XML" |
| Matching method | So theo profile (không chỉ từ khoá). Mỗi trường có trọng số, **cấu hình được per-transaction** | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| 10 categories | Certifications, Education, Employers, Executive Type, Job Titles, Languages, Management Level, Skills, Taxonomies, Experience Range — **user cấu hình trọng số từng cái** | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| Output | Overall score 0–100 + sub-scores per category + analysis messages, kết quả xếp theo overall score | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| Indexed fields | Location (country, region, municipality, postal code, geo), skills, taxonomies, certifications, licenses, languages, title, employer, years experience, education (school, degree name/type/major, minimum GPA, graduation status) + flags (author, speaker, military, patents, security) + user-specified custom fields | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| Performance | "sub second" transaction times, chạy trên AWS | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| Bimetric Score API | Chấm điểm một tập documents cùng lúc (batch scoring) | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — nav menu liệt kê |

### 7.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Matching algorithm | **Proprietary** profile-based — không công bố chi tiết thuật toán | ✅ [specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — chỉ nêu "profile-based" |
| Search types | Hybrid Boolean + Semantic ("the only engine that allows hybrid" — vendor claim, chưa kiểm chứng) | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| Infrastructure | AWS, "sub second" | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |
| API | REST với SDKs. Nhóm: Querying (Match by Document/Id, Search), Document Management, Index Management, Bimetric Score, Matching UI, Account, Sub-Accounts | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — nav menu |
| Pricing model | Credit-based consumption — suy luận từ "sub-account credit allocation" và "credit alerts" trên nav | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — nav links |
| Embedding/model | **Không nêu.** Trang không mô tả dùng embedding model nào hay vector DB nào | ✅ [cùng trang](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — đã đọc hết |

### 7.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Loại hình | B2B API — bán cho ATS/nền tảng tuyển dụng tích hợp | ✅ [specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — developer-facing docs, SDKs, sub-accounts |
| Pricing | Credit-based, hợp đồng enterprise | ✅ suy luận từ sub-account credit allocation. Chi tiết: 🔍 [Transaction Cost page](https://developer.textkernel.com/tx-platform/v9/transaction-cost/) |
| End-user | Không phục vụ trực tiếp UV hay HR đơn lẻ | ✅ hiển nhiên từ docs |

### 7.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| Không phải sản phẩm end-user — cần tích hợp | ✅ [specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) — developer docs |
| Thuật toán proprietary, không open-source | ✅ cùng trang — không có GitHub/source code link |
| Giá theo hợp đồng enterprise | 🔍 [Transaction Cost](https://developer.textkernel.com/tx-platform/v9/transaction-cost/) |
| Vendor claim "most robust" — marketing, chưa kiểm chứng bên ngoài | ✅ [specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) |

### 7.6 🔍 Bạn tự kiểm tra

1. Mở https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/
2. Đọc: 10 categories matching là gì? Điểm con hiện thế nào?
3. Mở https://developer.textkernel.com/tx-platform/v9/search-match/overview/differentiators/
4. Mở https://developer.textkernel.com/tx-platform/v9/transaction-cost/ → check giá
5. Ghi nhận: đây là B2B API, SmartATS khác ở chỗ nào?

---

## 8. OpenCATS — ATS mã nguồn mở

**URL:** https://opencats.org

### 8.1 Làm gì

| Tính năng | Mô tả | Nguồn |
|---|---|---|
| ATS đầy đủ vòng đời | Quản lý ứng viên, CV, job orders, pipeline, clients, contacts | ✅ [OpenCATS docs — Introduction](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Careers page | Trang tuyển dụng công khai | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Email templates | Mẫu email | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Calendar + Reporting | Lịch, báo cáo | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Skill tagging | Gắn tag kỹ năng (thay cho resume parsing đã mất) | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "Resume parsing and resume keyword search were lost over time. Skill tagging is offered as the substitute" |
| Multi-user | "from one user to hundreds" | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |

### 8.2 Làm thế nào

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| AI/Scoring | **Không có.** Resume parsing và keyword search đã bị mất qua thời gian | ✅ [OpenCATS docs](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Workflow | Thủ công — HR đọc CV, gắn tag, chuyển trạng thái | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — suy luận từ feature list không có automation |
| Nguồn gốc | Tách ra từ sản phẩm thương mại CATS (CATSOne), hai bên không liên kết | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "split from the commercial CATS product (CATSOne), and the two are unaffiliated" |

### 8.3 Công nghệ

| Thành phần | Chi tiết | Nguồn |
|---|---|---|
| Database | MySQL | ✅ [OpenCATS docs](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — nhắc trong backup section |
| Backend | PHP — suy luận từ cộng đồng, **trang docs không nêu rõ** | 🔍 bạn check https://github.com/opencats/OpenCATS → xem ngôn ngữ chính |
| Deployment | Self-hosted: local, LAN, VPS, shared hosting, public web server | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Security | "security is the user's responsibility" | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |

### 8.4 Mô hình kinh doanh

| Thông tin | Chi tiết | Nguồn |
|---|---|---|
| Giá | Miễn phí, mã nguồn mở | ✅ [opencats.org](https://opencats.org) |
| Support | Cộng đồng + tài liệu, không có help desk | ✅ [OpenCATS docs](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "community and documentation only, with no help desk" |

### 8.5 Hạn chế

| Hạn chế | Nguồn |
|---|---|
| **Không có AI** — không chấm điểm, không so khớp | ✅ [OpenCATS docs](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Resume parsing đã mất | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) |
| Yếu cho high-volume | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "limited bulk features" |
| Không đồng bộ calendar ngoài | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "No external calendar sync" |
| Access control hạn chế | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "Record-level restriction is being worked on" |
| Tự thừa nhận kém hơn ATS trả phí | ✅ [cùng trang](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) — "does not compete with most modern paid applicant tracking systems feature for feature" |
| Không rõ còn active | 🔍 bạn check https://github.com/opencats/OpenCATS → xem commit gần nhất |

### 8.6 🔍 Bạn tự kiểm tra

1. Mở https://opencats-documentation.readthedocs.io/en/latest/introduction.html → đọc overview
2. Vào https://github.com/opencats/OpenCATS → xem commit gần nhất (đánh giá có còn active?)
3. Xem ngôn ngữ chính (PHP?) → xác nhận công nghệ
4. Ghi nhận: không có AI → đây là baseline "ATS mở nhưng không thông minh"

---

## Bảng so sánh tổng hợp

> Nguồn cho từng ô: xem mục chi tiết của từng sản phẩm ở trên. Ô nào ghi "?" = chưa kiểm chứng (trang chặn bot hoặc thông tin gián tiếp).

| Tiêu chí | Jobscan | TopCV | ITviec | VNWorks | Workable | LinkedIn | Textkernel | OpenCATS | **SmartATS** |
|---|---|---|---|---|---|---|---|---|---|
| **Ai thấy điểm** | UV | UV (trả phí?) | HR | UV? | HR | HR | Phần mềm | — | **Cả hai** |
| **Có giải thích** | Từ khoá thiếu | ? | 3 lý do? | Gợi ý sửa? | Tóm tắt + match | Tiêu chí có/thiếu | Điểm con | — | **Nguồn + mạnh + thiếu** |
| **Thuật toán** | Keyword | ? | ? | ? | Semantic | LLM + ranking | Profile hybrid | — | **3 tầng dự phòng** |
| **Ẩn danh** | Không | ? | Giấu SĐT? | ? | Không (chỉ skip protected chars) | Không (chỉ skip sensitive data) | Không | — | **Compile-time** |
| **Mã nguồn** | Đóng | Đóng | Đóng | Đóng | Đóng | Đóng | Đóng | **Mở** | **Mở** |
| **Giá** | Freemium | Trả phí xem? | Gói cao cấp? | ? | Thuê bao | License | Enterprise | Miễn phí | **Miễn phí** |
| **Nối hai phía** | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | **✓** |

## Kết luận từ khảo sát chi tiết

1. **Không sản phẩm nào** cho cả ứng viên và HR thấy **cùng một điểm** có giải thích → vẫn đúng như §2.5 `khao-sat.md`.
2. **Thuật toán phổ biến nhất** là keyword matching ([Jobscan](https://www.jobscan.co/resume-score)) và semantic matching ([Workable](https://resources.workable.com/backstage-at-workable/screening-assistant), [Textkernel](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/)). [LinkedIn](https://business.linkedin.com/hire/ai-transparency/hire) dùng LLM nhưng không nói rõ model. → SmartATS ghép 3 kỹ thuật là hợp lý.
3. **Ẩn danh thực sự** (loại bỏ thông tin cá nhân khỏi dữ liệu gửi AI) → không sản phẩm nào làm ở mức compile-time. [Workable](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) chỉ "does not use protected characteristics". [LinkedIn](https://business.linkedin.com/hire/ai-transparency/hire) chỉ "does not evaluate on name, age, gender…"
4. **Mã nguồn mở có AI** → chỉ SmartATS. [OpenCATS](https://opencats-documentation.readthedocs.io/en/latest/introduction.html) mở nhưng không có AI.

## Việc còn phải làm

- [ ] 🔍 Bạn check TopCV trên trình duyệt (mục 2.6) — link: https://www.topcv.vn/dieu-kien-giao-dich-chung
- [ ] 🔍 Bạn check ITviec trên trình duyệt (mục 3.6) — link: https://itviec.com/blog/ai-match-gioi-thieu/
- [ ] 🔍 Bạn check VietnamWorks trên trình duyệt (mục 4.6) — link: https://www.vietnamworks.com
- [ ] 🔍 Bạn chạy thử Jobscan miễn phí (mục 1.6) — link: https://www.jobscan.co/resume-score
- [ ] 🔍 Bạn tải LinkedIn PDF (mục 6.6) — link: https://business.linkedin.com/content/dam/lem/business/en/hire/hiring-assistant/LTS-hiring-assistant-ES-v01.pdf
- [ ] 🔍 Check OpenCATS GitHub có còn active (mục 8.6) — link: https://github.com/opencats/OpenCATS
- [ ] 🔍 Đọc Textkernel differentiators + pricing (mục 7.6) — link: https://developer.textkernel.com/tx-platform/v9/search-match/overview/differentiators/
- [ ] Cập nhật kết quả check vào file này (thay 🔍/⚠️ thành ✅ hoặc ❌)
