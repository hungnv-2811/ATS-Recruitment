# Tài liệu dự án — đọc theo giai đoạn

Dự án đi qua 5 giai đoạn: **Khảo sát → Phân tích → Thiết kế → Cài đặt, triển khai → Kiểm thử**. Mỗi tài liệu
thuộc một giai đoạn và phải truy ngược được về giai đoạn trước (`khao-sat.md` §2.0).

## Thứ tự đọc cho người mới

1. `khao-sat.md` — vì sao sản phẩm tồn tại, đối thủ, luật.
2. `khao-sat-chuc-nang.md` — làm những chức năng nào, học từ sản phẩm nào.
3. `phan-tich.md` — yêu cầu FR/NFR, ràng buộc, các quyết định QĐ-C và QĐ-D.
4. `use-cases.md` — từng use case theo bước.
5. `tieu-chi-danh-gia-code.md` — dùng khi đọc code.

## Bản đồ tài liệu

| Giai đoạn | Tài liệu | Nội dung |
|---|---|---|
| Khảo sát | `khao-sat.md` | Chương 2: lý do tồn tại, 8 sản phẩm có sẵn, công nghệ họ dùng, điểm khác biệt, pháp lý, phiếu khảo sát |
| | `khao-sat-chuc-nang.md` | Mục đích → mục tiêu → cây chức năng; ma trận chức năng × 8 sản phẩm; quyết định Theo / Tham khảo / Khác / Bỏ |
| | `project-brief.md` | Bối cảnh, OKR, USP, phạm vi |
| Phân tích | `phan-tich.md` | Chương 3: tác nhân, FR-01…FR-24, NFR-01…NFR-14, RB1–RB10, truy vết, QĐ-C1…C3, QĐ-D1…D8 |
| | `use-cases.md` | Đặc tả UC-01…UC-13, hai chuỗi trạng thái |
| | `ra-soat.md` | *Đã được thay thế*; giữ bảng chỗ code đang nợ S1–S9 |
| Thiết kế | `architecture.md` | Kiến trúc, các ADR |
| | `database-design.md` | Schema theo module |
| | `contracts.md` | Hợp đồng API |
| | `ai-integration.md` | Pipeline 3 tầng, prompt, ẩn danh |
| | `wireframes.md` | Màn hình |
| | `thiet-ke/uc05-xem-truoc-diem.md` | Bổ dọc UC-05 từ màn hình xuống DB |
| | `tieu-chi-danh-gia-code.md` | Chấm code hiện có theo từng yêu cầu: Giữ / Sửa / Viết mới |
| Cài đặt, triển khai | `ke-hoach-uu-tien.md` | Thứ tự làm phần còn nợ |
| | `team-assignment.md`, `weekly-plan.md`, `worklog/` | Phân công, kế hoạch tuần, nhật ký |
| | `code-review.md` | Quy ước review |
| Kiểm thử | `kiem-chung/` | Thí nghiệm phá để hiểu và báo cáo kiểm chứng |

## Quy ước

- Mỗi yêu cầu có mã (FR, NFR, RB, QĐ). Tài liệu sau nhắc tới yêu cầu nào thì ghi mã, không chép lại nội dung.
- Đổi một quyết định thì sửa ở `phan-tich.md` trước, rồi mới sửa code.
- Chỗ nào là đề xuất chưa duyệt thì ghi rõ là đề xuất.
