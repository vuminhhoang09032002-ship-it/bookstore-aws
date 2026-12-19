---
title : "Blog 2"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 3.2. </b> "
---

## Tự động kiểm duyệt ảnh tải lên với S3, EventBridge, Step Functions và Rekognition

**Liên kết bài đăng:** *(cập nhật link bài đăng trên AWS Study Group)*

### Bài toán

Người bán sách cần tải ảnh bìa lên. Ảnh có thể rất lớn, sai tỉ lệ, thậm chí chứa nội dung không phù hợp. Nếu cho ảnh đi qua API Gateway và Lambda thì vướng giới hạn dung lượng payload và tốn thời gian chạy Lambda.

### Luồng xử lý

1. Client gọi `GET /books/{id}/{fileName}` để nhận **presigned URL** (hết hạn sau 5 phút, ký kèm `Content-Type`).
2. Client tải ảnh **thẳng lên S3** bằng `PUT`, không đi qua Lambda.
3. S3 gửi sự kiện *Object Created* sang **Amazon EventBridge**; rule `BookInventoryImageUpload-Rule` khởi chạy state machine.
4. **AWS Step Functions** (`BookInventory-ImageValidation`) thực hiện:
   - Gọi **Amazon Rekognition** `DetectModerationLabels`. Ảnh có nhãn không phù hợp sẽ bị loại.
   - Resize ảnh hợp lệ về **400x600** và lưu vào bucket published.
   - Xoá ảnh gốc.
5. Ảnh được phân phối qua **Amazon CloudFront** với Origin Access Identity; bucket không mở công khai.

### Vì sao dùng Step Functions?

- Mỗi bước là một Lambda nhỏ, dễ kiểm thử riêng.
- Có retry và nhánh xử lý lỗi khai báo sẵn, không phải tự viết.
- Xem được lịch sử từng lần chạy trên console, rất tiện khi gỡ lỗi.

### Bài học

- Presigned URL phải ký đúng `Content-Type` (`image/jpeg`, `image/png`); client gửi header khác sẽ bị S3 từ chối.
- Bật versioning cho bucket thì khi dọn dẹp phải xoá cả các phiên bản cũ.
- Chi phí chủ yếu nằm ở Rekognition, tính theo số ảnh.
