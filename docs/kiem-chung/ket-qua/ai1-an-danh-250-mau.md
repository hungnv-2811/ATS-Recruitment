# Đo chất lượng ẩn danh (NFR-04)

> 23/12/2026 · `SimpleAnonymizer` · chạy lại: `dotnet test src/Tests/ATS.AiScreening.Tests --filter AnonymizerBenchmarkTests --logger "console;verbosity=detailed"`

**Kết luận: chưa đạt ngưỡng trên cách viết chưa gặp.** Con số nên trích khi báo cáo là cột "vòng 2, lần chạy đầu".

Tỷ lệ chặn, kèm khoảng tin cậy 95% (Wilson):

| Loại | Ngưỡng | Vòng 1, lần chạy đầu (50 mẫu) | Vòng 2, lần chạy đầu (50 mẫu) | Sau khi vá (250 mẫu) |
|---|---|---|---|---|
| Email | 100% | 86,0% [73,8; 93,0] | 100% [92,9; 100] | 100% |
| Số điện thoại | 100% | 88,0% [76,2; 94,4] | 100% [92,9; 100] | 100% |
| CCCD/CMND | 100% | 100% [92,9; 100] | 100% [92,9; 100] | 100% |
| Link | 100% | 82,0% [69,2; 90,2] | 84,0% [71,5; 91,7] | 100% |
| Năm sinh | 100% | 66,0% [52,2; 77,6] | 86,0% [73,8; 93,0] | 100% |
| Tuổi | 100% | 82,0% [69,2; 90,2] | 66,0% [52,2; 77,6] | 100% |
| Giới tính | 100% | 78,0% [64,8; 87,2] | 74,0% [60,4; 84,1] | 100% |
| Tên người | ≥ 90% | 70,0% [62,2; 76,8] | 88,0% [81,8; 92,3] | 100% |
| Địa chỉ | ≥ 90% | 70,0% [56,2; 80,9] | 20,0% [11,2; 33,0] | 100% |
| Xoá nhầm kỹ năng, kinh nghiệm | 0 | 0 | 0 | 0 |

## Đọc bảng này thế nào

- Mỗi vòng: khoá regex, sinh 50 mẫu với tên, địa danh, cách viết khác, chạy **một lần** và ghi số. Sau đó mới vá.
- Cột "sau khi vá" gồm 150 mẫu phát triển và hai tập kiểm tra. Các mẫu này đã được nhìn thấy, nên 100% chỉ chứng minh
  không hồi quy, **không** chứng minh chất lượng trên CV mới.
- Vòng 2 vẫn lọt nhiều cách ghi nhãn mới ("Hộ khẩu:", "Location:", "Tuổi đời:", "Giới:"). Regex theo nhãn luôn thua cách viết
  chưa gặp. Hướng cải thiện: thêm tầng `IPiiRedactor` (NER hoặc LLM chạy nội bộ) trước regex.

## Giới hạn

- Mẫu là tổng hợp, sinh bằng khuôn (`tools/experiments/anonymizer/gen_samples.py`), không phải CV thật.
- Người viết khuôn cũng là người viết regex (cùng một công cụ AI), nên chưa độc lập như QĐ-D3 yêu cầu.
  **TV2 cần tự soạn 50 mẫu**, thay vào `anonymizer-heldout2.jsonl`, chạy một lần và ghi số đó vào đây.
