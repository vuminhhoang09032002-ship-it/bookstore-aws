# Báo cáo Workshop – Bob's Used Bookstore Serverless

Site Hugo dựng từ **Workshop-template** (theme `hugo-theme-learn`), nội dung viết dựa trên mã nguồn `bookstore-aws`.

## Chạy thử

```powershell
winget install Hugo.Hugo.Extended
hugo server
```

Mở http://localhost:1313. Tiếng Việt là ngôn ngữ mặc định (`_index.md`), tiếng Anh ở `_index.en.md`.

> Nếu Hugo báo lỗi không tìm thấy file, hãy chuyển thư mục về đường dẫn ngắn (ví dụ `D:\bookstore-workshop`) vì Windows giới hạn độ dài đường dẫn 260 ký tự.

## Cấu trúc nội dung

| Mục | Thư mục |
|---|---|
| 5. Workshop | `content/5-Workshop` |
| 5.1 Giới thiệu (kiến trúc, luồng, dịch vụ) | `5.1-Workshop-overview` |
| 5.2 Các bước chuẩn bị | `5.2-Prerequisite` |
| 5.3 Cấu trúc mã nguồn | `5.3-Source-code` |
| 5.4 Triển khai CDK (5.4.1 – 5.4.4) | `5.4-Deploy` |
| 5.5 Kiểm thử (5.5.1 – 5.5.3) | `5.5-Testing` |
| 5.6 Giám sát, CI/CD, chi phí (5.6.1 – 5.6.3) | `5.6-Operations` |
| 5.7 Dọn dẹp | `5.7-Cleanup` |

Nếu bạn đã có site báo cáo FCJ (Worklog, Proposal, Blogs...), chỉ cần chép thư mục `content/5-Workshop` và `static/images/5-Workshop` vào site đó.

## Việc cần làm tiếp

1. **Chèn ảnh chụp màn hình**: mỗi trang có các dòng chú thích `<!-- Ảnh minh hoạ: ... -->` ghi rõ cần chụp màn hình gì. Lưu ảnh vào `static/images/5-Workshop/<mục>/` rồi thay chú thích bằng
   `![Mô tả](/images/5-Workshop/5.4.1/01.png?featherlight=false&width=90pc)`.
   Nhớ che Account ID, ARN, URL API thật.
2. **Điền kết quả kiểm thử**: thay `⬜` bằng ✅/❌ ở 5.5.2 và 5.7.
3. **baseURL**: khi đưa lên GitHub Pages, sửa `baseURL` trong `config.toml` (ví dụ `https://<user>.github.io/<repo>/`).
4. Mục 5.6.2 (CI/CD GitHub Actions) là phần mở rộng, repo gốc chưa có file workflow. Nếu không làm phần này, hãy xoá trang hoặc ghi rõ là đề xuất.
