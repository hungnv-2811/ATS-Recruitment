# SmartATS — Project Brief v0.2

**Ngày:** 2026-12-13
**Phiên bản:** 0.2 (multi-industry, pilot IT)
**Trạng thái:** Nháp đã duyệt sơ bộ bởi chủ nhiệm nhóm — chờ review của nhóm trước khi khoá

---

## 1. Bối cảnh — vì sao SmartATS tồn tại trong 2026?

Thị trường tuyển dụng VN 2026 đã có 3 lớp đối thủ, mỗi lớp có vấn đề riêng:

| Lớp | Đối thủ tiêu biểu | Đa ngành? | Khoảng trống còn lại |
|-----|-------------------|-----------|----------------------|
| Job board đa ngành + AI | TopCV + Toppy AI, VietnamWorks + AI Checker | Có | Đóng tính năng AI vào paywall; hộp đen về cách chấm |
| Job board chuyên ngành | ITviec AI Match (IT) | Không | Không phục vụ fresher; không có ngành khác |
| ATS enterprise quốc tế | Workable, Greenhouse | Có | Giá cao (~$100–300/tháng); không có bản tiếng Việt chuẩn; không tự host |

Trong khi đó, mọi ngành ở VN đều có 2 nỗi đau đối xứng:

> "Ứng viên gửi CV nhiều nơi không có phản hồi, không biết CV thiếu gì so với JD, hay ý của thị trường nói chung và công ty đích nói riêng. CV quá nhiều HR sàng lọc và đánh giá kém hiệu quả."

Nỗi đau này không phụ thuộc ngành — là bản chất của mismatch thông tin. Nhưng công cụ hiện có đang đóng cửa (TopCV trả phí, Workable đắt) hoặc thiên lệch ngành (ITviec IT only).

## 2. Vấn đề cốt lõi

Trong tuyển dụng tại VN 2026, việc đối chiếu CV với JD vẫn phụ thuộc trực giác và thời gian của con người. Gây 2 lãng phí đối xứng:

- Ứng viên gửi hàng chục CV không có feedback nào về điểm thiếu
- HR nhận hàng trăm CV không có cách sàng lọc có giải thích

Các giải pháp hiện có hoặc trả phí cao, hoặc không minh bạch về cách chấm, hoặc không bảo vệ được dữ liệu cá nhân khỏi dịch vụ AI bên ngoài.

## 3. Người dùng mục tiêu (platform 2-chiều, đa ngành)

### 3.1. Side A — Ứng viên

- **Phổ:** Mọi ngành, cấp fresher/junior (dưới 3 năm KN)
- **Pilot phase:** Sinh viên IT năm 3–4 và junior developer (vì nhóm có thể tự tạo dataset và test tốt nhất)
- **Phase 2:** Mở marketing, sales, kế toán (có vocabulary file + benchmark riêng)

### 3.2. Side B — HR

- **Phổ:** HR công ty cỡ vừa (10–200 người), mọi ngành
- **Pilot phase:** Công ty tech (vì gần nhóm, dễ phỏng vấn)
- **Phase 2:** Mở agency marketing, SME đa ngành

### 3.3. Kiến trúc đa ngành — Industry Pack

TopCV đa ngành nhưng mô hình chung cho mọi ngành, không tùy biến. SmartATS pluggable per industry:

```
Industry Pack = {
    vocabulary.yaml      ← Danh mục kỹ năng + aliases của ngành
    prompt_scoring.txt   ← Prompt riêng cho ngành (nếu cần)
    jd_template.txt      ← Mẫu JD chuẩn của ngành (cho preview)
    benchmark_pairs.jsonl ← Dataset test của ngành
}
```

Thêm 1 ngành = 1 PR với 4 file, không đổi core.

## 4. Mục tiêu đo được (OKR)

| # | Mục tiêu | Chỉ số đo (KPI) | Cách đo |
|---|----------|------------------|---------|
| 1 | Ứng viên nhận feedback có ích TRƯỚC khi nộp | % ứng viên dùng preview rồi quyết định không nộp vì score thấp | Log `ai_score_cache` + `applications` |
| 2 | HR giảm thời gian sàng lọc 1 lô CV | Từ 3–5h (manual) → < 30 phút (có AI xếp hạng) | Timestamp của `ScreeningJob` |
| 3 | Mọi điểm AI đều có nhãn nguồn + lý do | 100% response có `adapter_used` + `strengths` + `gaps` | ArchitectureTest ép port |
| 4 | Có ≥ 2 Industry Pack chạy end-to-end demo | 2 Pack: IT + 1 ngành khác | Demo trực tiếp khi bảo vệ |

## 5. Giá trị khác biệt (USP)

1. **PII compile-time** (`AnonymizedCv` ctor `internal`) — không đối thủ nào có; universal.
2. **Nhãn nguồn điểm công khai** — mỗi điểm phải ghi "AI / Embedding / Keyword"; tránh HR so nhầm 2 thang điểm.
3. **Fallback 3 tầng** — Keyword adapter không cần mạng; không bao giờ "AI đang lỗi".
4. **Industry-pluggable architecture** — mở ngành mới = thêm 1 Pack, không đổi code lõi. TopCV không có; Workable có nhưng giá cao + đóng.

## 6. Phạm vi KHÔNG làm

- Tạo CV chỉ ở mức tối giản (bổ sung 24/12/2026 theo yêu cầu chủ dự án, thay cho "Không tạo CV"): điền form →
  một file DOCX theo một bố cục duy nhất. **Không** chọn mẫu, không xuất PDF, không lưu nháp, không sửa CV đã
  tạo (muốn đổi thì tạo CV mới) — không cạnh tranh với công cụ làm CV chuyên dụng
- Không là marketplace công cộng
- Không xử lý thanh toán
- Không fine-tune model riêng cho từng ngành (chỉ thêm vocabulary + prompt)
- Không tích hợp cổng tuyển dụng ngoài

## 7. Tầm nhìn sau học phần

Open source portfolio project trên GitHub. Mục tiêu dài hạn:
- Repo chất lượng để chứng minh năng lực kỹ sư
- 1–2 công ty tech thử deploy làm nội bộ
- Trở thành framework để công ty tự build ATS cho ngành của họ

## 8. Rủi ro lớn nhất

| Rủi ro | Mức | Giảm thiểu |
|--------|-----|------------|
| Platform 2-chiều × đa ngành × 4 người × 10 tuần = quá tham vọng | Cao | Pilot IT sâu; ngành khác CHỈ demo architecture, không benchmark sâu |
| Benchmark 1 ngành tốt không bảo đảm ngành khác tốt | Cao | Ghi rõ limitations trong README |
| LLM bias khác nhau theo ngành | Trung bình | Snapshot test 5 cặp mỗi ngành phụ, note "demo-quality" |
| "Đa ngành" nghe giống TopCV generic | Cao | Narrative: *"Industry-pluggable, privacy-first, transparent"* — không nói "đa ngành phổ dụng" |
| Chưa có HR phỏng vấn | Cao | Dùng báo cáo thứ cấp đa ngành (JobsGO) + ghi rõ |
| Nghị định 356/2025 chưa đọc kỹ | Trung bình | Chương 2 khảo sát pháp lý |

## 9. Một câu định vị

> SmartATS là hệ quản lý tuyển dụng open-source, kiến trúc đa ngành (industry-pluggable), pilot cho IT fresher/junior tại Việt Nam. Ứng viên biết CV khớp JD bao nhiêu và thiếu gì trước khi nộp; HR xếp hạng CV với lý do rõ ràng; dữ liệu cá nhân được bảo vệ ở cấp kiểu dữ liệu (compile-time); mở ngành mới chỉ cần thêm 1 Industry Pack.
