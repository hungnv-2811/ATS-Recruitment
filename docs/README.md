# Tài liệu dự án — đọc theo giai đoạn

Dự án đi qua 5 giai đoạn: **Khảo sát → Phân tích → Thiết kế → Cài đặt, triển khai → Kiểm thử**. Mỗi tài liệu
thuộc một giai đoạn và phải truy ngược được về giai đoạn trước.

## Thứ tự đọc cho người mới

1. `khao-sat.md` — vì sao sản phẩm tồn tại, đối thủ, luật.
2. `phan-tich.md` — yêu cầu FR/NFR, ràng buộc, các quyết định QĐ-C và QĐ-D, việc còn nợ (§3.11).
3. `use-cases.md` — từng use case theo bước.
4. `thiet-ke-base.md` — công nghệ, sơ đồ, luồng chấm điểm cốt lõi.

## Bản đồ tài liệu

| Giai đoạn | Tài liệu | Nội dung |
|---|---|---|
| Khảo sát | `khao-sat.md` | Lý do tồn tại, sản phẩm có sẵn, công nghệ họ dùng, điểm khác biệt, pháp lý, phiếu khảo sát |
| | `khao-sat-doi-thu-chi-tiet.md` | Từng đối thủ: tính năng, nguồn, cách tự kiểm chứng |
| Phân tích | `phan-tich.md` | Tác nhân, FR, NFR, RB, truy vết, QĐ-C1…C3, QĐ-D1…D8, việc còn mở §3.11 |
| | `use-cases.md` | Đặc tả use case, chuỗi trạng thái |
| | `ra-soat.md` | *Đã được thay thế*; giữ bảng chỗ code đang nợ |
| Thiết kế | `thiet-ke-base.md` | Công nghệ và nguồn tham khảo, 5 sơ đồ, giải thích `ScoreCvService` |
| | `architecture.md` | Kiến trúc, các ADR |
| | `database-design.md` | Schema theo module |
| | `contracts.md` | Hợp đồng API |
| | `ai-integration.md` | Pipeline 3 tầng, prompt, ẩn danh |
| | `wireframes.md` | Màn hình |
| | `thiet-ke/uc05-xem-truoc-diem.md` | Bổ dọc UC-05 từ màn hình xuống DB |
| Cài đặt, triển khai | `phan-cong.md` | 3 thành viên, việc từng tháng |
| | `code-review.md` | Quy ước review |
| Kiểm thử | `kiem-chung/` | Thí nghiệm phá để hiểu và báo cáo kiểm chứng |

## Quy ước

- Mỗi yêu cầu có mã (FR, NFR, RB, QĐ). Tài liệu sau nhắc tới yêu cầu nào thì ghi mã, không chép lại nội dung.
- Đổi một quyết định thì sửa ở `phan-tich.md` trước, rồi mới sửa code.
- Chỗ nào là đề xuất chưa duyệt thì ghi rõ là đề xuất.
