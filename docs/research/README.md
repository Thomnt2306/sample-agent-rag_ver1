
# Quy chuẩn ghi chú nghiên cứu

Tài liệu này quy định cách ghi chú nghiên cứu trong thư mục `docs/research/` để các thành viên có thể đọc, đối chiếu và tái sử dụng kết quả dễ dàng.

## 1. Mục tiêu

- Ghi lại quá trình nghiên cứu có cấu trúc, dễ truy vết.
- Tách rõ ghi chú thử nghiệm và tổng quan tài liệu.
- Giảm tình trạng ghi chép rời rạc, khó tổng hợp khi viết báo cáo hoặc thuyết trình.

## 2. Phạm vi thư mục

- `docs/research/notes/`: ghi chú theo ngày, theo bài toán, theo prototype.
- `docs/research/literature-review/`: tổng hợp bài báo, bài viết, benchmark, hướng tiếp cận.

Khuyến nghị: mỗi chủ đề nghiên cứu chính nên có ít nhất 1 file trong `notes/` và 1 file tổng hợp liên quan trong `literature-review/`.

## 3. Quy tắc đặt tên file

- Dùng chữ thường và kebab-case.
- Tránh tên chung chung như `note1.md`, `test.md`.
- Nên đặt tên theo mẫu:
  - `chu-de-chinh-YYYYMMDD.md` cho ghi chú theo ngày.
  - `chu-de-chinh-prototype.md` cho ghi chú thử nghiệm.
  - `chu-de-chinh-survey.md` hoặc `chu-de-chinh-review.md` cho tổng quan.

Ví dụ:

- `ocr-dms-mcp-20260507.md`
- `ocr-dms-mcp-prototype.md`
- `agentic-ai-planning-survey.md`

## 4. Mẫu nội dung cho file notes

Sao chép khung sau cho mỗi file trong `notes/`:

```md
# [Tên nghiên cứu ngắn]

## Mục tiêu
- Bài toán cần giải quyết là gì?
- Giả thuyết chính là gì?

## Bối cảnh
- Tại sao cần nghiên cứu vấn đề này?
- Ràng buộc kỹ thuật/nghiệp vụ hiện tại?

## Thiết kế thử nghiệm
- Đầu vào:
- Cấu hình/model:
- Công cụ hỗ trợ:
- Cách đo lường:

## Kết quả
- Kết quả định lượng:
- Nhận xét định tính:

## Vấn đề gặp phải
- Lỗi/hạn chế:
- Nguyên nhân nghi ngờ:

## Hướng xử lý tiếp
- [ ] Việc 1
- [ ] Việc 2

## Tài liệu liên quan
- Link issue/PR/code:
- Link tài liệu tham khảo:
```

## 5. Mẫu nội dung cho file literature-review

Sao chép khung sau cho mỗi file trong `literature-review/`:

```md
# [Chủ đề tổng quan]

## Câu hỏi nghiên cứu
- Câu hỏi 1
- Câu hỏi 2

## Nguồn tài liệu
- Tên tài liệu + link + năm

## Tổng hợp phương pháp
- Phương pháp A:
- Phương pháp B:

## So sánh nhanh
| Phương pháp | Ưu điểm | Hạn chế | Độ phù hợp với dự án |
|---|---|---|---|
| A | ... | ... | ... |
| B | ... | ... | ... |

## Kết luận tạm thời
- Hướng ưu tiên trước mắt:
- Hướng cần nghiên cứu thêm:
```

## 6. Nguyên tắc cập nhật

- Mọi thay đổi đáng kể trong prototype cần được ghi lại trong vòng 24h.
- Nếu kết quả làm thay đổi hướng tiếp cận, cập nhật cả `notes/` và file tổng hợp trong `literature-review/`.
- Mỗi file nên có phần "Hướng xử lý tiếp" để dễ bàn giao.

## 7. Liên kết với các thư mục khác

- Khi ghi chú có liên quan đến cấu hình MCP, dẫn link sang `configs/mcp/`.
- Khi ghi chú có liên quan đến mã nguồn, dẫn link sang `src/dms-mcp/` hoặc `src/dms-engine/`.
- Khi ghi chú có liên quan đến hướng dẫn kỹ thuật, đồng bộ thông tin trong `docs/specs/`.
