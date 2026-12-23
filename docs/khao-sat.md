# Chương 2 — Khảo sát

> Bản chốt 19/12/2026 · Nhóm 3 · Tài liệu gốc của dự án: mọi yêu cầu ở `phan-tich.md` phải truy ngược
> được về một mục trong file này. Số liệu thị trường và đối thủ đều có link nguồn đã mở ra đọc (tra cứu
> 19/12/2026); điều nhóm tự suy luận ghi rõ là *nhận định của nhóm*.

## 2.0. Vị trí của khảo sát trong quy trình

Dự án đi qua 5 giai đoạn: **Khảo sát → Phân tích → Cài đặt → Triển khai → Kiểm thử**. Khảo sát trả lời
5 câu hỏi, mỗi câu là đầu vào cho một giai đoạn sau.

| Câu hỏi khảo sát | Trả lời ở mục | Dùng ở giai đoạn |
|---|---|---|
| Vì sao sản phẩm này cần tồn tại? | 2.1 | Phân tích: mục tiêu, chỉ số đo |
| Người ta đang giải quyết vấn đề này bằng sản phẩm nào? | 2.3 | Phân tích: yêu cầu chức năng tối thiểu |
| Họ dùng công nghệ gì, dùng thế nào? | 2.4 | Cài đặt: thuật toán, kiến trúc |
| Ta khác gì, vì sao khác? | 2.5 | Phân tích: yêu cầu phi chức năng; Kiểm thử: điều phải chứng minh |
| Luật và người dùng đòi hỏi gì? | 2.6, 2.8 | Phân tích: ràng buộc; Triển khai: cấu hình dữ liệu |

## 2.1. Lý do sản phẩm tồn tại

AI chấm CV đã phổ biến ở phía nhà tuyển dụng, nhưng **người bị chấm, nhất là sinh viên mới ra trường,
gần như không được thấy điểm, không được giải thích, và dữ liệu cá nhân của họ đi thẳng vào mô hình AI**.

| Quan sát | Bằng chứng | Ý nghĩa với dự án |
|---|---|---|
| Doanh nghiệp VN đã dùng AI rộng rãi | 61,2% doanh nghiệp trong khảo sát của TopCV đã và đang ứng dụng AI trong vận hành ([TopCV Report 2025–2026](https://insights.topcv.vn/recruitment-report-2025-2026-eng)) | Câu hỏi không còn là "có dùng AI không" mà là dùng công bằng, minh bạch thế nào |
| Ứng viên phải trả tiền mới biết mình hợp đến đâu | TopCV bán dịch vụ đánh giá mức độ phù hợp hồ sơ–tin, kết quả hiện sau khi thanh toán ([Điều kiện giao dịch chung](https://www.topcv.vn/dieu-kien-giao-dich-chung)) | Nhu cầu phản hồi trước khi nộp có thật, nhưng sinh viên khó tiếp cận |
| Điểm AI phía HR không dành cho fresher | ITviec AI Match chỉ cho nhà tuyển dụng thấy điểm và 3 lý do, cần gói tin cao cấp, không áp dụng cho vị trí fresher ([ITviec](https://itviec.com/blog/ai-match-gioi-thieu/)) | Người dùng mục tiêu (sinh viên năm cuối) nằm ngoài vùng phục vụ |
| AI sàng lọc có thể thiên lệch | Amazon bỏ công cụ chấm CV vì nó tự hạ điểm CV có từ "women's", do học từ 10 năm hồ sơ chủ yếu của nam ([MIT Technology Review](https://www.technologyreview.com/2018/10/10/139858/), [Euronews/Reuters](https://www.euronews.com/2018/10/10/amazon-scraps-secret-ai-recruiting-tool-that-showed-bias-against-women)) | Không học từ dữ liệu tuyển cũ; ẩn thông tin nhân khẩu học; người ra quyết định cuối |
| Luật coi AI tuyển dụng là rủi ro cao | Xem 2.6 | Minh bạch và bảo vệ dữ liệu là bắt buộc, không phải điểm cộng |

**Vấn đề cốt lõi** (nhận định của nhóm): đối chiếu CV với JD tạo hai lãng phí đối xứng — ứng viên gửi
nhiều CV mà không biết mình thiếu gì; HR nhận nhiều CV mà không có cách xếp hạng có giải thích. Công cụ
có sẵn giải một phía, thu phí, hoặc không nói cách chấm.

**Giới hạn:** chưa có số liệu sơ cấp về tỷ lệ sinh viên được phản hồi; phiếu ở 2.8 sẽ đo.

## 2.2. Ý tưởng chính và phạm vi

**Một câu:** SmartATS là hệ quản lý tuyển dụng mã nguồn mở, trong đó **cùng một điểm phù hợp CV–JD có
giải thích** được cho cả ứng viên (trước khi nộp) và HR (khi xếp hạng) cùng thấy, và CV luôn được ẩn danh
trước khi đến AI.

Quyết định đã chốt ngày 19/12/2026:

| # | Quyết định | Lựa chọn |
|---|---|---|
| Q1 | Người dùng chính | Cả hai phía: ứng viên và HR |
| Q2 | Ngành nghề | Một ngành cho cả hệ thống (cấu hình `AI_INDUSTRY`), thí điểm IT; theo từng tin là hướng phát triển |
| Q3 | Đo mục tiêu 1 | Bằng nhật ký xem trước điểm |

| Phía | Việc chính | Giá trị nhận được |
|---|---|---|
| Ứng viên | Tải nhiều CV, xem trước điểm với từng tin, nộp, theo dõi trạng thái, xoá tài khoản | Biết kỹ năng còn thiếu trước khi nộp, miễn phí trong hạn mức |
| HR | Đăng tin, sàng lọc cả lô, xem danh sách xếp hạng có lý do, hẹn phỏng vấn với câu hỏi AI gợi ý, đánh giá | Giảm thời gian đọc CV; mỗi điểm có nguồn và lý do để tự kiểm tra |
| Quản trị viên | Quản lý tài khoản | Vận hành |

**Mục tiêu đo được** (MT):

| Mã | Mục tiêu | Chỉ số | Cách đo |
|---|---|---|---|
| MT1 | Ứng viên nhận phản hồi trước khi nộp | Tỷ lệ lượt xem trước dẫn tới "không nộp" hoặc "nộp CV khác" | Nhật ký xem trước điểm |
| MT2 | HR sàng lọc nhanh | Lô 100 CV xong dưới 30 phút | Thời điểm bắt đầu/kết thúc lô |
| MT3 | Điểm minh bạch | 100% điểm có nhãn nguồn + điểm mạnh + điểm thiếu | Test kiến trúc + test API |
| MT4 | Đa ngành | Demo 2 ngành (IT + 1 ngành khác) | Demo khi bảo vệ |

**Không làm:** tạo CV, chợ việc làm công cộng, thanh toán, tự huấn luyện mô hình, kết nối cổng tuyển dụng
ngoài, ra quyết định tuyển tự động, ứng dụng di động riêng, đăng nhập mạng xã hội.

## 2.3. Sản phẩm có sẵn

Nhóm khảo sát 8 sản phẩm, chia 4 nhóm. Không sản phẩm nào vừa cho **cả hai phía** thấy **cùng một điểm có
giải thích**, vừa **mở mã nguồn**.

| Sản phẩm | Nhóm | Điểm CV–JD | Ai thấy điểm | Có giải thích | Truy cập |
|---|---|---|---|---|---|
| [Jobscan](https://www.jobscan.co/resume-score) | Công cụ cho ứng viên | Match Rate 0–100%, khuyên ≥ 75% | Ứng viên | Danh sách từ khoá còn thiếu | Miễn phí có giới hạn, trả phí |
| [VietnamWorks](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) ¹ | Cổng việc làm VN | Tỷ lệ phù hợp hồ sơ–yêu cầu | Ứng viên | Có gợi ý chỉnh sửa | Trên cổng VietnamWorks |
| [TopCV](https://www.topcv.vn/dieu-kien-giao-dich-chung) | Cổng việc làm VN | Mức độ phù hợp hồ sơ–tin | Ứng viên (trả phí) | Không công bố cách chấm | Trả phí theo lượt |
| [ITviec AI Match](https://itviec.com/blog/ai-match-gioi-thieu/) | Cổng việc làm VN | "Smart Scoring" + 3 lý do | Nhà tuyển dụng | 3 lý do; không nêu mô hình | Gói tin cao cấp; không cho fresher |
| [Workable](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) | ATS thương mại | Điểm + xếp hạng + tóm tắt | HR | Tóm tắt + danh sách yêu cầu | Thuê bao; AI tính theo credit |
| [LinkedIn Hiring Assistant](https://business.linkedin.com/hire/ai-transparency/hire) | ATS/sourcing thương mại | Đánh giá hồ sơ so với yêu cầu | HR | Chỉ ra tiêu chí có và thiếu | Gói Recruiter |
| [Textkernel Search & Match](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) | Động cơ B2B (API) | Điểm tuyệt đối 0–100 + điểm con | Phần mềm tích hợp nó | Điểm con theo nhóm dữ liệu | Hợp đồng doanh nghiệp |
| [OpenCATS](https://opencats.org) | ATS mã nguồn mở | Không có | — | — | Miễn phí, tự cài |

¹ Thông tin VietnamWorks lấy từ bài tổng hợp của Cake, chưa đối chiếu trang chính thức của VietnamWorks.

- **Công cụ cho ứng viên** (Jobscan, VietnamWorks): chỉ so CV với một JD dán vào, không nối với quy trình
  của HR. Jobscan nói rõ ATS thật không chấm CV theo con số của họ; Match Rate là công cụ minh hoạ
  ([Jobscan](https://www.jobscan.co/resume-checker)).
- **Cổng việc làm VN** (TopCV, ITviec): có AI, nhưng mỗi bên phục vụ một phía và cần trả tiền. ITviec có
  cách bảo vệ riêng tư đáng học: nhà tuyển dụng xem nội dung CV nhưng chỉ có thông tin liên hệ khi ứng
  viên đồng ý.
- **ATS thương mại** (Workable, LinkedIn): mạnh nhất về AI, dữ liệu hàng trăm triệu hồ sơ, nhưng đóng mã
  nguồn và chỉ HR thấy điểm.
- **Mã nguồn mở** (OpenCATS): đủ vòng đời tuyển dụng, tự cài được, nhưng không có AI; chính tài liệu của họ
  thừa nhận ATS giá rẻ thường nhiều tính năng hơn
  ([OpenCATS docs](https://opencats-documentation.readthedocs.io/en/latest/introduction.html)).

**Bổ sung 23/12/2026 — bốn chức năng học từ sản phẩm khác** (tra cứu tài liệu trợ giúp chính thức; không tính vào
8 sản phẩm so sánh điểm ở bảng trên):

| Sản phẩm | Họ làm gì | SmartATS làm gì |
|---|---|---|
| [Greenhouse](https://support.greenhouse.io/hc/en-us/articles/360025225732-Reject-a-candidate-) | Từ chối kèm lý do và email cho ứng viên | FR-25; ứng viên thấy luôn lý do |
| [Indeed](https://www.indeed.com/help/job-seekers/articles/4412589551757-my-jobs-managing-applied-jobs?hl=en&co=US) | Ứng viên theo dõi trạng thái đơn, biết nhà tuyển dụng đã xem | FR-26 |
| [Ashby](https://docs.ashbyhq.com/ai-assisted-application-review) | AI đánh giá từng tiêu chí, có trích dẫn từ hồ sơ | FR-27; thêm bước kiểm trích dẫn có thật |
| [Teal](https://intercom.help/tealhq-9a9274919b13/en/articles/9524864-using-job-matching) | So CV với tin, chỉ ra từ khoá đã có ở nơi khác trong hồ sơ của mình | FR-28 |

**Cách kiểm chứng:** mở từng link, tìm đúng câu mô tả tính năng. Với Jobscan, tự chạy một lần miễn phí với
CV và JD thật, chụp màn hình đưa vào phụ lục.

## 2.4. Công nghệ các sản phẩm có sẵn dùng, và dùng thế nào

Không kỹ thuật nào đủ một mình: cái rẻ thì dễ bị lừa, cái mạnh thì tốn tiền và khó giải thích. SmartATS
ghép 3 kỹ thuật (1, 3, 4) thành 3 tầng dự phòng, dùng kỹ thuật 2 ở dạng nhỏ, và **không** dùng kỹ thuật 5.

| Kỹ thuật | Ai dùng, dùng thế nào | Ưu | Nhược | SmartATS |
|---|---|---|---|---|
| 1. So khớp từ khoá có trọng số | Jobscan ưu tiên: kỹ năng cứng, học vị (khi JD đòi bằng cao), chức danh, kỹ năng mềm, từ khoá khác; số từ và số liệu thành tích không tính vào điểm ([Jobscan](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/)) | Không cần mạng, tức thì, giải thích được từng từ | Không hiểu đồng nghĩa; dễ bị nhồi từ khoá | Tầng 3 `KeywordScoringAdapter` |
| 2. Trích xuất CV/JD thành hồ sơ có cấu trúc + danh mục kỹ năng | Textkernel trích chức danh, học vấn, kỹ năng từ JD thành truy vấn ([BCS](https://www.bcs.org/media/7624/textkernel-ss2019.pdf)); so theo chức danh, số năm kinh nghiệm, kỹ năng, học vấn, địa điểm ([Bullhorn KB](https://kb.bullhorn.com/bh4sf/Content/BH4SF/Topics/searchAndMatchFeatures.htm)) | So từng trường, ra điểm con | Cần danh mục lớn, công duy trì | `SkillCatalog` + Industry Pack |
| 3. Tìm kiếm ngữ nghĩa / lai | Textkernel so bằng hồ sơ thay vì từ khoá, tìm lai Boolean + ngữ nghĩa, điểm 0–100 kèm điểm con ([specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/)); Workable nhận ra cụm từ tương đương ([Workable](https://resources.workable.com/backstage-at-workable/screening-assistant)) | Hiểu "Node" ≈ "Node.js" | Khó giải thích vì sao gần | Tầng 2 Embedding (cosine) |
| 4. LLM đánh giá và tác tử | LinkedIn Hiring Assistant dùng LLM trên Azure OpenAI và mô hình mã nguồn mở tinh chỉnh, chia tác tử con: phân tích yêu cầu, tìm người, đánh giá, liên hệ ([LinkedIn](https://business.linkedin.com/content/dam/lem/business/en/hire/hiring-assistant/LTS-hiring-assistant-ES-v01.pdf)); chỉ ra tiêu chí có và thiếu ([AI transparency](https://business.linkedin.com/hire/ai-transparency/hire)) | Hiểu ngữ cảnh, viết lý do | Tốn tiền, có thể bịa, bị chèn lệnh qua CV | Tầng 1 OpenAI, JSON: điểm + điểm mạnh + điểm thiếu; sinh câu hỏi phỏng vấn |
| 5. Học máy từ dữ liệu tuyển cũ | Amazon huấn luyện trên 10 năm hồ sơ; mô hình học luôn thiên lệch của dữ liệu ([MIT Technology Review](https://www.technologyreview.com/2018/10/10/139858/)) | Khớp "gu" tuyển của công ty | Sao chép thiên lệch; cần nhiều dữ liệu | **Không dùng** |

Hai kỹ thuật bảo vệ người dùng: **ẩn liên hệ tới khi ứng viên đồng ý** (ITviec) và **ẩn danh dữ liệu từ
CV** (Workable, [Workable AI](https://workable.com/workable-ai)). SmartATS ép ẩn danh **ở mức kiểu dữ
liệu** (`AnonymizedCv`): không đường nào đưa CV thô tới AI mà vẫn biên dịch được.

## 2.5. SmartATS khác gì, và vì sao

```mermaid
quadrantChart
    title Chỉ SmartATS cho cả hai phía thấy cùng một điểm có giải thích
    x-axis Một phía thấy điểm --> Cả ứng viên và HR thấy
    y-axis Không công bố cách chấm --> Có lý do và điểm thiếu
    quadrant-1 Hai phía, có giải thích
    quadrant-2 Một phía, có giải thích
    quadrant-3 Một phía, không công bố
    quadrant-4 Chưa thấy sản phẩm nào
    Jobscan: [0.15, 0.85]
    ITviec AI Match: [0.35, 0.85]
    Workable: [0.15, 0.72]
    LinkedIn: [0.35, 0.72]
    Textkernel: [0.15, 0.60]
    VietnamWorks: [0.35, 0.60]
    TopCV: [0.20, 0.30]
    SmartATS: [0.80, 0.80]
```

Vị trí đặt theo ô, không theo điểm số chính xác. OpenCATS không có trên bản đồ vì không chấm điểm.

| Điểm khác | Vì sao cần (từ khảo sát) | Sản phẩm gần nhất làm gì | Kiểm thử phải chứng minh |
|---|---|---|---|
| Cùng một điểm cho ứng viên và HR | Fresher bị loại khỏi AI Match; xem điểm ở TopCV phải trả tiền | Jobscan cho ứng viên, Workable cho HR, không bên nào nối hai đầu | Điểm xem trước = điểm HR thấy với cùng CV và tin |
| Mỗi điểm ghi nguồn và lý do | Ba thang điểm dễ bị so nhầm; luật đòi minh bạch | Textkernel có điểm con; LinkedIn chỉ ra tiêu chí thiếu | 100% phản hồi có `AdapterUsed`, `strengths`, `gaps` |
| Ẩn danh bắt buộc ở mức kiểu | Luật BVDLCN 2025; bài học Amazon | Workable có ẩn danh tuỳ chọn | Không đường nào gọi AI bằng CV thô **và** tỷ lệ chặn đạt ngưỡng |
| Luôn có điểm dù AI lỗi | Dịch vụ AI ngoài có thể chậm, hết hạn mức, mất mạng | Sản phẩm thương mại không công bố | Ngắt OpenAI vẫn có điểm Từ khoá trong ngân sách thời gian |
| Mã nguồn mở, thêm ngành bằng 1 file | Doanh nghiệp nhỏ, trường học không trả nổi ATS thương mại | OpenCATS mở nhưng không có AI | Demo 2 ngành chỉ bằng đổi `AI_INDUSTRY` |

Điều **cố ý không khác**: AI chỉ hỗ trợ, người ra quyết định cuối — LinkedIn cũng vậy: AI đưa bằng chứng,
nhà tuyển dụng quyết ([Computer Weekly](https://www.computerweekly.com/news/366638878/LinkedIn-touts-agentic-AI-to-slash-recruitment-time)).

## 2.6. Ràng buộc pháp lý và đạo đức

Luật Việt Nam bắt buộc; luật EU và New York không áp dụng trực tiếp nhưng là chuẩn mực quốc tế mà một dự
án mã nguồn mở nên theo. Nhóm không phải luật sư: bảng này để rút ra yêu cầu kỹ thuật, không phải ý kiến
pháp lý. **Việc còn lại:** đọc nguyên văn trên [Thư viện Pháp luật](https://thuvienphapluat.vn/documents/law.aspx?id=Q%3DpnM05ESTTm) và ghi số điều vào cột giữa.

| Văn bản | Nội dung liên quan | Yêu cầu rút ra |
|---|---|---|
| Luật Bảo vệ dữ liệu cá nhân 2025 (91/2025/QH15) | Hiệu lực 01/01/2026; theo LuatVietnam, nhà tuyển dụng phải xoá dữ liệu ứng viên không trúng tuyển ([LuatVietnam](https://luatvietnam.vn/bao-ve-du-lieu-ca-nhan-3465-tag.html)) | Ứng viên tự xoá tài khoản (UC-12); **mới:** xoá/ẩn danh hồ sơ bị từ chối sau thời hạn |
| Nghị định 356/2025/NĐ-CP | Ban hành 31/12/2025, hiệu lực 01/01/2026, thay NĐ 13/2023 ([EY](https://www.ey.com/vi_vn/technical/tax/tax-and-law-updates/nghi-dinh-so-356-2025-nd-cp-quy-dinh-chi-tiet-mot-so-dieu-va-bien-phap-thi-hanh-luat-bao-ve-du-lieu-ca-nhan), [PwC](https://www.pwc.com/vn/vn/publications/2026/20260128-new-rules-personal-data-protection.pdf)); 5 chương 42 điều, phân loại dữ liệu cơ bản/nhạy cảm ([LuatVietnam](https://luatvietnam.vn/dan-su/nghi-dinh-356-2025-nd-cp-quy-dinh-chi-tiet-luat-bao-ve-du-lieu-ca-nhan-422896-d1.html)); chú trọng biện pháp kỹ thuật như khử nhận dạng ([LSVN](https://lsvn.vn/ranh-gioi-giua-quan-tri-nhan-su-va-bao-ve-du-lieu-ca-nhan-nhin-tu-vu-novagroup-a175952.html)) | Ẩn danh trước khi gửi AI; xin đồng ý khi tải CV; không gửi tuổi, giới tính, số CCCD cho AI |
| Nghị định 330/2026/NĐ-CP | Xử phạt vi phạm bảo vệ dữ liệu cá nhân ([EY](https://www.ey.com/content/dam/ey-unified-site/ey-com/vi-vn/technical/tax/documents/ey-vn-decree-330-providing-sanctions-for-personal-data-protection.pdf)) | Kiểm thử **chất lượng** ẩn danh, không chỉ "có bước ẩn danh" |
| EU AI Act (2024/1689), Phụ lục III điểm 4(a) | AI tuyển dụng, lọc hồ sơ, đánh giá ứng viên là rủi ro cao ([AI Act Service Desk](https://ai-act-service-desk.ec.europa.eu/es/node/464)), kể cả khi người quyết định cuối ([DLA Piper](https://knowledge.dlapiper.com/dlapiperknowledge/globalemploymentlatestdevelopments/2026/eu-commission-publishes-draft-guidelines-on-high-risk-ai-in-employment)); nghĩa vụ: quản lý rủi ro, quản trị dữ liệu, tài liệu kỹ thuật, lưu vết, minh bạch, con người giám sát; ngày áp dụng lùi từ 02/08/2026 sang 02/12/2027 theo thoả thuận chính trị ([McCann FitzGerald](https://www.mccannfitzgerald.com/knowledge/data-privacy-and-cyber-risk/employment-spotlight-eu-ai-act-draft-guidelines-on-high-risk-ai-classification)) | Nhật ký mỗi lần chấm; HR luôn là người đổi trạng thái; tài liệu kỹ thuật công khai |
| Luật địa phương 144/2021 New York | Công cụ quyết định tuyển dụng tự động phải được kiểm toán thiên lệch độc lập trong vòng một năm trước khi dùng ([Norton Rose Fulbright](https://www.nortonrosefulbright.com/en-us/knowledge/publications/e90da0c0/new-york-city-begins-enforcing-restrictions-on-the-use-of-artificial-intelligence)) | Test công bằng: cặp CV chỉ khác tên/giới tính phải cùng điểm |

## 2.7. Lựa chọn công nghệ của SmartATS

| Thành phần | Chọn | Vì sao | Đã cân nhắc |
|---|---|---|---|
| Kiến trúc | Modular Monolith + Clean Architecture + Ports & Adapters | Nhóm 4 người, 10 tuần: một lần triển khai, ranh giới module rõ để làm song song; cổng AI đổi nhà cung cấp được | Microservices: tốn công vận hành; monolith một khối: khó chia việc |
| Backend | ASP.NET Core 10, EF Core 10 | Kiểu tĩnh cho phép ép ẩn danh lúc biên dịch, test kiến trúc bằng reflection; nhóm đã học C#; .NET 10 hỗ trợ dài hạn | Node.js, Java Spring |
| Cơ sở dữ liệu | PostgreSQL 16 | Transaction, UNIQUE chống nộp trùng, partial index, upsert nguyên tử cho hạn mức (đã kiểm chứng 200 request đồng thời), schema tách theo module | SQL Server, MySQL, SQLite, MongoDB |
| Hàng đợi | Redis 7 + Worker | Lô 200–300 CV không chờ được trong một request; Redis nhẹ | Gọi đồng bộ, Hangfire, RabbitMQ/Kafka — Redis đủ nhưng phải tự làm giao nhận an toàn |
| Giao diện | Blazor Server | Một ngôn ngữ C#, dùng lại DTO, không cần build JS | React/Angular, Razor Pages |
| AI | OpenAI → Embedding → Từ khoá theo Industry Pack | Luôn có điểm, mỗi tầng ghi rõ nguồn | Chỉ LLM; chỉ từ khoá; tự huấn luyện (rủi ro kiểu Amazon) |
| Ẩn danh | `AnonymizedCv` + bộ lọc regex | Trình biên dịch ép đường đi dữ liệu | Chỉ quy ước trong code |
| Triển khai | Docker Compose, 6 dịch vụ | Một lệnh trên máy 8 GB RAM | Cài tay, Kubernetes |

## 2.8. Khảo sát người dùng

Phiếu kiểm tra 5 giả thuyết; ngưỡng xác nhận ghi **trước** khi thu phiếu. **Chưa có kết quả** — điền sau
khi đóng phiếu, kèm file xuất từ Google Form vào `docs/khao-sat/`. Không điền số ước đoán.

**Cách làm:** phiếu trực tuyến ẩn danh (không thu họ tên, email, SĐT). Ứng viên: sinh viên năm 3–4 và người
đi làm ≤ 3 năm, ≥ 30 phiếu. HR: ≥ 5 phiếu và phỏng vấn sâu 2–3 người, 15 phút mỗi người.

| Giả thuyết | Câu hỏi | Xác nhận nếu | Nếu sai thì | Kết quả |
|---|---|---|---|---|
| G1. Ứng viên muốn biết mức phù hợp trước khi nộp | U4, U5 | TB U4 ≥ 4/5 và ≥ 60% chọn "kỹ năng còn thiếu" ở U5 | Giảm vai trò xem trước | … |
| G2. Ứng viên giữ nhiều bản CV | U3 | ≥ 50% giữ từ 2 bản | Một CV / ứng viên là đủ | … |
| G3. Người dùng lo AI đọc dữ liệu cá nhân | U6, U7 | U7 − U6 ≥ 1 điểm | Ẩn danh vẫn giữ (luật) nhưng không là điểm bán hàng | … |
| G4. HR chỉ tin điểm AI khi có lý do và nguồn | H5, H6 | ≥ 60% chọn "thấy lý do" hoặc "biết nguồn" | Giản lược phần giải thích | … |
| G5. HR mất nhiều thời gian lọc sơ bộ | H2, H3 | H2 × H3 ≥ 3 giờ/tin ở ≥ 1/2 số phiếu | Sàng lọc lô không phải ưu tiên | … |

**Thử nghiệm đối chứng (1 buổi):** 5 bạn, mỗi bạn 1 CV và 1 JD thật, chạy cả Jobscan và SmartATS; ghi 2
điểm, danh sách kỹ năng thiếu mỗi bên nêu, và câu trả lời "bên nào giúp bạn sửa CV hơn, vì sao".

### Phiếu ứng viên

| # | Câu hỏi | Kiểu trả lời |
|---|---|---|
| U1 | Bạn đang là: sinh viên / mới tốt nghiệp / đã đi làm 1–3 năm / khác | Một lựa chọn |
| U2 | Bạn thường tìm việc ở đâu? (TopCV, ITviec, VietnamWorks, LinkedIn, Facebook, khác) | Nhiều lựa chọn |
| U3 | Bạn có giữ nhiều phiên bản CV cho các vị trí khác nhau không? (Không / 2 bản / ≥ 3 bản) | Một lựa chọn |
| U4 | Trước khi nộp, bạn có muốn biết CV phù hợp với tin bao nhiêu % không? | Thang 1–5 |
| U5 | Nếu có điểm phù hợp, bạn muốn thấy thêm gì? (điểm mạnh, kỹ năng còn thiếu, gợi ý sửa CV, so với ứng viên khác) | Nhiều lựa chọn |
| U6 | Bạn có lo ngại khi CV (họ tên, SĐT, địa chỉ) được gửi cho AI xử lý không? | Thang 1–5 |
| U7 | Nếu hệ thống tự ẩn thông tin cá nhân trước khi gửi AI, bạn có yên tâm hơn không? | Thang 1–5 |
| U8 | Sau khi nộp, bạn có thường biết hồ sơ đang ở bước nào không? (Luôn / Đôi khi / Hầu như không) | Một lựa chọn |
| U9 | Bạn muốn được báo kết quả qua kênh nào? (Email, trên web, Zalo/SMS) | Nhiều lựa chọn |
| U10 | Điều bạn khó chịu nhất khi ứng tuyển trực tuyến là gì? | Trả lời ngắn |

### Phiếu HR

| # | Câu hỏi | Kiểu trả lời |
|---|---|---|
| H1 | Quy mô công ty (< 50 / 50–200 / 200–1000 / > 1000 người) | Một lựa chọn |
| H2 | Trung bình một tin nhận bao nhiêu hồ sơ? (< 20 / 20–100 / 100–300 / > 300) | Một lựa chọn |
| H3 | Bạn mất bao lâu để lọc sơ bộ một hồ sơ? (< 1 / 1–3 / 3–5 / > 5 phút) | Một lựa chọn |
| H4 | Công ty đang dùng công cụ gì để quản lý ứng viên? (Excel, email, phần mềm ATS, cổng việc làm) | Nhiều lựa chọn |
| H5 | Bạn có tin một điểm phù hợp do AI chấm để xếp hạng hồ sơ không? | Thang 1–5 |
| H6 | Điều kiện để bạn tin điểm đó? (thấy lý do, biết điểm do AI hay đếm từ khoá, xem CV gốc, khác) | Nhiều lựa chọn |
| H7 | Khi AI chưa chấm được một hồ sơ, bạn muốn hệ thống làm gì? (ẩn / vẫn hiện ở cuối / chặn thao tác) | Một lựa chọn |
| H8 | Bạn có tự soạn câu hỏi phỏng vấn riêng cho từng ứng viên không? | Một lựa chọn |
| H9 | Một bộ câu hỏi gợi ý từ CV + mô tả công việc có giúp bạn không? | Thang 1–5 |
| H10 | Công ty có quy định gì về việc gửi dữ liệu ứng viên cho dịch vụ AI bên ngoài? | Trả lời ngắn |

## 2.9. Kết luận khảo sát

Khảo sát **xác nhận hướng đi cốt lõi** của code đã có và chỉ ra **4 yêu cầu mới** (đã đưa vào
`phan-tich.md`: FR-19 → FR-23, NFR-04, NFR-05, NFR-12).

| Quyết định đã code | Khảo sát nói gì | Kết luận |
|---|---|---|
| Hai phía cùng thấy điểm | Khoảng trống có thật: 0/8 sản phẩm làm | Giữ |
| Dự phòng 3 tầng | Khớp 3/5 kỹ thuật thị trường dùng | Giữ |
| Không tự huấn luyện mô hình | Bài học Amazon; không có dữ liệu | Giữ |
| Ẩn danh `AnonymizedCv` | Luật VN, EU đều đòi | Giữ đường đi; **thêm ngưỡng chất lượng** |
| Nhãn nguồn điểm + lý do | Đối thủ tốt nhất cũng làm | Giữ |
| Một ngành cho cả hệ thống | Đủ cho đồ án | Giữ (Q2) |

Yêu cầu mới: (1) xoá/ẩn danh hồ sơ bị từ chối sau thời hạn; (2) nhật ký mỗi lần chấm; (3) test công bằng;
(4) ngưỡng chất lượng ẩn danh trong CI.

**Việc còn phải làm:** phát phiếu và điền G1–G5; thử nghiệm đối chứng với Jobscan; đọc nguyên văn NĐ 356 và
ghi số điều; đối chiếu trang chính thức VietnamWorks.

## Nguồn

Tra cứu 19/12/2026. Các link nằm ngay tại bảng có số liệu; danh sách đầy đủ:

- Sản phẩm: [Jobscan Match Rate](https://www.jobscan.co/resume-score) · [Jobscan tutorial](https://www.jobscan.co/blog/use-jobscan-to-get-past-an-applicant-tracking-system/) · [Jobscan resume checker](https://www.jobscan.co/resume-checker) · [TopCV Điều kiện giao dịch](https://www.topcv.vn/dieu-kien-giao-dich-chung) · [TopCV Report 2025–2026](https://insights.topcv.vn/recruitment-report-2025-2026-eng) · [ITviec AI Match](https://itviec.com/blog/ai-match-gioi-thieu/) · [Cake — công cụ AI chấm CV](https://www.cake.me/resources/cong-cu-ai-cham-diem-cv?locate=vi) · [Workable Screening Assistant](https://resources.workable.com/backstage-at-workable/screening-assistant) · [Workable AI guide](https://resources.workable.com/inside-hr/workable-ai-features-the-complete-guide-for-recruiters/) · [Workable AI](https://workable.com/workable-ai) · [LinkedIn Hiring Assistant](https://business.linkedin.com/content/dam/lem/business/en/hire/hiring-assistant/LTS-hiring-assistant-ES-v01.pdf) · [LinkedIn AI transparency](https://business.linkedin.com/hire/ai-transparency/hire) · [Computer Weekly](https://www.computerweekly.com/news/366638878/LinkedIn-touts-agentic-AI-to-slash-recruitment-time) · [Textkernel specs](https://developer.textkernel.com/tx-platform/v9/search-match/overview/specs/) · [Textkernel BCS](https://www.bcs.org/media/7624/textkernel-ss2019.pdf) · [Bullhorn KB](https://kb.bullhorn.com/bh4sf/Content/BH4SF/Topics/searchAndMatchFeatures.htm) · [OpenCATS](https://opencats.org) · [OpenCATS docs](https://opencats-documentation.readthedocs.io/en/latest/introduction.html)
- Thiên lệch: [MIT Technology Review](https://www.technologyreview.com/2018/10/10/139858/) · [Euronews/Reuters](https://www.euronews.com/2018/10/10/amazon-scraps-secret-ai-recruiting-tool-that-showed-bias-against-women)
- Pháp lý: [EY NĐ 356](https://www.ey.com/vi_vn/technical/tax/tax-and-law-updates/nghi-dinh-so-356-2025-nd-cp-quy-dinh-chi-tiet-mot-so-dieu-va-bien-phap-thi-hanh-luat-bao-ve-du-lieu-ca-nhan) · [PwC NĐ 356](https://www.pwc.com/vn/vn/publications/2026/20260128-new-rules-personal-data-protection.pdf) · [LuatVietnam NĐ 356](https://luatvietnam.vn/dan-su/nghi-dinh-356-2025-nd-cp-quy-dinh-chi-tiet-luat-bao-ve-du-lieu-ca-nhan-422896-d1.html) · [LuatVietnam BVDLCN](https://luatvietnam.vn/bao-ve-du-lieu-ca-nhan-3465-tag.html) · [LSVN](https://lsvn.vn/ranh-gioi-giua-quan-tri-nhan-su-va-bao-ve-du-lieu-ca-nhan-nhin-tu-vu-novagroup-a175952.html) · [Thư viện Pháp luật NĐ 356](https://thuvienphapluat.vn/documents/law.aspx?id=Q%3DpnM05ESTTm) · [EY NĐ 330](https://www.ey.com/content/dam/ey-unified-site/ey-com/vi-vn/technical/tax/documents/ey-vn-decree-330-providing-sanctions-for-personal-data-protection.pdf) · [EU AI Act Service Desk](https://ai-act-service-desk.ec.europa.eu/es/node/464) · [DLA Piper](https://knowledge.dlapiper.com/dlapiperknowledge/globalemploymentlatestdevelopments/2026/eu-commission-publishes-draft-guidelines-on-high-risk-ai-in-employment) · [McCann FitzGerald](https://www.mccannfitzgerald.com/knowledge/data-privacy-and-cyber-risk/employment-spotlight-eu-ai-act-draft-guidelines-on-high-risk-ai-classification) · [Norton Rose Fulbright](https://www.nortonrosefulbright.com/en-us/knowledge/publications/e90da0c0/new-york-city-begins-enforcing-restrictions-on-the-use-of-artificial-intelligence)
