---
title : "Kiểm thử luồng upload và kiểm duyệt ảnh"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.5.3. </b> "
---

### 5.5.3.1 Lấy presigned URL – `GET /books/{id}/{fileName}` (Customer)

```powershell
$UPLOAD_URL = (Invoke-RestMethod "$API/books/$BOOK_ID/cover.jpg" -Headers @{ Authorization = $TOKEN }).Data
$UPLOAD_URL
```

| Trường hợp | Kết quả |
|---|---|
| File `.jpg` / `.png`, sách tồn tại | **200 OK**, `Data` là presigned URL (hết hạn sau 5 phút, cấu hình bằng biến `EXPIRY_DURATION`) |
| Đuôi file khác (ví dụ `.gif`) | **400** `Only .jpg and .png file is allowed` |
| `BookId` không tồn tại | **404** `Book not found for id ...` |

### 5.5.3.2 Upload ảnh lên S3

Presigned URL được ký kèm `Content-Type`, nên khi upload phải gửi **đúng** header này (`image/jpeg` cho `.jpg`, `image/png` cho `.png`):

```powershell
Invoke-WebRequest -Uri $UPLOAD_URL -Method Put -InFile .\cover.jpg -ContentType "image/jpeg"
```

Kết quả: **200 OK**, ảnh nằm ở `s3://bookinventoryservice-coverpage-images-<account>-<region>/<BookId>/cover.jpg`.

### 5.5.3.3 Theo dõi workflow trong Step Functions

1. Mở **Step Functions → State machines → BookInventory-ImageValidation**.
2. Ở tab **Executions**, chọn execution mới nhất (được EventBridge khởi chạy vài giây sau khi upload).
3. Xem **Graph view**: với ảnh hợp lệ, các bước `ValidateImage` → `ResizeImage` → `Delete-Image` đều xanh và kết thúc ở `Image-validation-workflow-Successful`.

<!-- Ảnh minh hoạ: Step Functions Graph view của execution thành công -->

### 5.5.3.4 Kiểm tra kết quả

| Kiểm tra | Kết quả mong đợi |
|---|---|
| Bucket ảnh gốc | File `<BookId>/cover.jpg` đã bị xoá (bucket có versioning nên vẫn còn phiên bản cũ ở chế độ *Show versions*) |
| Bucket published | Có `<BookId>/cover.jpg` kích thước 400x600, `Content-Type: image/jpeg` |
| CloudFront | Mở `https://<distribution>.cloudfront.net/<BookId>/cover.jpg` trên trình duyệt thấy ảnh |

<!-- Ảnh minh hoạ: ảnh bìa hiển thị qua CloudFront -->

### 5.5.3.5 Trường hợp ảnh không hợp lệ

Upload một ảnh có nội dung bị cấm (theo danh sách nhãn của Rekognition: *Explicit Nudity, Suggestive, Violence, Visually Disturbing, Rude Gestures, Drugs, Tobacco, Alcohol, Gambling, Hate Symbols*):

- Execution kết thúc ở trạng thái **Failed** tại bước `Image-Safe-Check`.
- Ảnh **vẫn nằm** trong bucket ảnh gốc để kiểm tra thủ công, không xuất hiện trong bucket published.

{{% notice note %}}
EventBridge rule chỉ bắt file có đuôi `.png`, `.PNG`, `.jpg`, `.JPG`. File `.jpeg` sẽ không kích hoạt workflow; API cũng chỉ cấp presigned URL cho `.jpg` và `.png`.
{{% /notice %}}
