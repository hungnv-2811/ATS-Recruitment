# Kế hoạch ưu tiên phần còn nợ

> 20/12/2026 · Nhóm 3 · Thực hiện QĐ-D2 (`phan-tich.md` §3.10). Chốt **thứ tự**, chưa chốt lịch: số giờ
> ở đây là **ước lượng của nhóm**, chưa đo. Khi có số giờ công còn lại, cắt từ cuối bảng lên.

## 1. Nguyên tắc xếp thứ tự

1. **Luật trước** (RB10): thiếu là sai luật, không phải thiếu tính năng.
2. **Điểm khác biệt cốt lõi** (`khao-sat.md` §2.5): thiếu thì sản phẩm không còn lý do tồn tại.
3. **Mục tiêu đo được** MT1–MT4: thiếu thì khi bảo vệ không có số để trình bày.
4. **Hiệu năng và độ bền**: có code chạy được rồi mới tối ưu.
5. **Kiểm toán định kỳ**: làm sau cùng, có thể chuyển sang hướng phát triển.

Trong cùng một nhóm, việc **mở khoá việc khác** làm trước (ví dụ FR-19 trước FR-20).

## 2. Bảng thứ tự

| # | Mức | Việc | Mã | Vì sao ở vị trí này | Phụ thuộc | Ước lượng | Chủ trì gợi ý |
|---|---|---|---|---|---|---|---|
| 1 | P1 | Nhật ký mỗi lần chấm | FR-19, NFR-12 | EU AI Act đòi lưu vết; MT1 và nhật ký đổi điểm của FR-22 đều cần nó | — | 10 giờ | TV4 + TV1 (bảng, migration) |
| 2 | P1 | Hàng đợi Worker không mất việc (Redis Streams) | NFR-08, S1 | Không có thì MT2 (lô 100 CV) không đáng tin; lỗi mức P1 của `ra-soat` | — | 12 giờ | TV1 |
| 3 | P1 | Ô đồng ý xử lý dữ liệu khi tải CV và khi nộp đơn | FR-23 | Luật BVDLCN, NĐ 356; là đầu vào của FR-21 (biết ai đồng ý giữ 12 tháng) | — | 8 giờ | TV2 + TV3 |
| 4 | P1 | Job Worker ẩn danh hồ sơ Từ chối hết hạn | FR-21, UC-13 | Luật BVDLCN Điều 25; `RetentionPolicy` đã có, còn thiếu job chạy hằng ngày | 3 | 6 giờ | TV2 |
| 5 | P1 | Báo cáo MT1 từ nhật ký (khung 72 giờ) | FR-20 | Không có thì MT1 không có số | 1 | 4 giờ | TV1 |
| 6 | P1 | Chạy kiểm chứng phân quyền chéo | NFR-01 | Bảo mật; script `tn-sec-idor.sh` đã có, chỉ cần chạy và sửa nếu lọt | — | 4 giờ | TV2 |
| 7 | P1 | Tập 200 mẫu ẩn danh, đo trên tập kiểm tra | NFR-04 | Luật đòi khử nhận dạng; hiện chỉ đo trên 21 mẫu phát triển | — | 18 giờ | TV4 (phát triển), TV2 (kiểm tra) — QĐ-D3 |
| 8 | P2 | Ngắt mạch khi OpenAI treo trong lô | NFR-07, S5 | MT2 "lô 100 CV < 30 phút" đang trượt (~50 phút) | 2 | 8 giờ | TV4 |
| 9 | P2 | Danh sách xếp hạng không kéo toàn văn CV | NFR-09, S4 | Hiệu năng; sửa nhỏ (projection) | — | 4 giờ | TV2 |
| 10 | P2 | Đo chống chèn lệnh trên OpenAI thật | NFR-11 | Lớp chống đã có, chưa đo; tốn ít tiền API | — | 3 giờ | TV4 |
| 11 | P2 | Chốt cách nâng tầng ở hồ sơ HR khi ứng viên đã có điểm AI | FR-22, QĐ-D5 | Câu còn mở ở QĐ-D5; quyết định trước, code sau | — | 3 giờ | TV4 |
| 12 | P3 | Kiểm toán công bằng mức 2 (impact ratio) | NFR-05 | Mức 1 đã có test; mức 2 cần tập CV tổng hợp có nhãn nhóm | 7 | 10 giờ | TV4 |
| 13 | P3 | Điền username thật vào CODEOWNERS | S9 | Việc nhỏ, không ảnh hưởng chức năng | — | 0,5 giờ | TV1 |

**Tổng ước lượng:** P1 ≈ 62 giờ · P2 ≈ 18 giờ · P3 ≈ 10,5 giờ. Chưa tính viết báo cáo, slide, video demo
và xác nhận MT4 với giảng viên (QĐ-D8).

## 2b. Tiến độ (cập nhật 23/12/2026)

| # | Trạng thái | Bằng chứng / còn thiếu |
|---|---|---|
| 1 | Xong | `ScoringLogTests`, màn Nhật ký chấm |
| 2 | Xong | `RedisStreamsQueueTests` (Redis thật), `ket-qua/q2-kill-worker-that.txt` |
| 3 | Xong | Ô đồng ý khi tải CV (bắt buộc) và khi nộp (tuỳ chọn, không tích sẵn), rút được |
| 4 | Xong | `RetentionTests`; chạy thật đã ẩn danh 2 hồ sơ quá 30 ngày của dữ liệu mẫu |
| 5 | Xong | Test Postgres khung 72 giờ; số MT1 thật cần người dùng thật |
| 6 | Xong | 38 phép thử chéo, 0 lọt |
| 7 | **Một phần** | Có 250 mẫu và test CI; tập kiểm tra **độc lập** do TV2 soạn chưa có, số đo trên mẫu chưa gặp chưa đạt ngưỡng |
| 8 | Xong | `ket-qua/net1-lo-100-openai-treo.txt` |
| 9 | Xong | `ket-qua/db1-xep-hang-5000.txt` |
| 10 | **Chưa đo** | Test `Category=AiSmoke` đã sẵn, cần khoá OpenAI |
| 11 | Xong | QĐ-D5, dòng "Đã chọn" |
| 12 | **Một phần** | Tầng Từ khoá đạt 1,00; OpenAI chưa đo (cần khoá) |
| 13 | **Một phần** | Đã điền TV1, TV3; thiếu username của TV2 và TV4 |

## 3. Nếu không đủ thời gian

| Cắt | Hệ quả | Ghi vào báo cáo ở đâu |
|---|---|---|
| #12 (công bằng mức 2) | Chỉ chứng minh được mức 1 | Hạn chế đã biết, hướng phát triển |
| #10 (đo trên OpenAI) | NFR-11 dừng ở "có lớp chống, chưa đo" | Hạn chế đã biết |
| #8 (ngắt mạch) | MT2 chỉ đạt khi OpenAI phản hồi bình thường | Ghi rõ điều kiện đo của MT2 |

**Không cắt nhóm P1.** Nếu P1 không vừa thời gian còn lại, thu hẹp phạm vi **trong** từng việc (ví dụ #7:
giảm tập kiểm tra nhưng vẫn giữ tách riêng), không bỏ cả việc.

## 4. Việc cần nhóm cung cấp

- Số tuần còn lại, số giờ mỗi người mỗi tuần, ngày bảo vệ → để đổi bảng trên thành lịch.
- Xác nhận phân vai chủ trì (cột cuối dựa trên `team-assignment.md`).
