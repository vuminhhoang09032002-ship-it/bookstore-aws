---
title : "Kiểm thử Book Inventory API"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.5.2. </b> "
---

Đặt biến URL API (lấy từ output `BookInventoryService-APIEndpointOutput`, bỏ dấu `/` cuối):

```powershell
$API = "https://<api-id>.execute-api.ap-southeast-1.amazonaws.com/prod"
```

### 5.5.2.1 Thêm sách – `POST /books` (Customer)

```powershell
$body = @{
  name = "2020: The Apocalypse"; author = "Li Juan"; bookType = "Hardcover"
  condition = "Like New"; genre = "Mystery, Thriller & Suspense"
  publisher = "Astral Publishing"; year = 2024; isbn = "6556784356"
  summary = "Bobs used book serverless"; price = 5; quantity = 10
} | ConvertTo-Json

$BOOK_ID = (Invoke-RestMethod "$API/books" -Method Post `
  -Headers @{ Authorization = $TOKEN } -ContentType "application/json" -Body $body).Data
$BOOK_ID
```

Kết quả mong đợi: **201 Created**, body có dạng `{"Message":"Created","Data":"<BookId>"}`. Bản ghi xuất hiện trong bảng DynamoDB `BookInventory`.

<!-- Ảnh minh hoạ: Postman POST /books trả 201 -->
<!-- Ảnh minh hoạ: DynamoDB Explore items bảng BookInventory -->

### 5.5.2.2 Xem chi tiết sách – `GET /books/{id}` (công khai)

```powershell
Invoke-RestMethod "$API/books/$BOOK_ID"
```

Kết quả: **200 OK** với thông tin sách; **404** nếu id không tồn tại.

### 5.5.2.3 Liệt kê sách có phân trang – `GET /books` (công khai)

```powershell
$page1 = Invoke-RestMethod "$API/books?pageSize=2&cursor=null"
$page1.Data.Books
$page2 = Invoke-RestMethod "$API/books?pageSize=2&cursor=$([uri]::EscapeDataString($page1.Data.Cursor))"
```

- `pageSize`: số bản ghi mỗi trang (mặc định 10).
- `cursor=null` lấy trang đầu; dùng giá trị `cursor` trong response để lấy trang kế tiếp.
- Khi `cursor` trả về rỗng (`""`) nghĩa là đã hết dữ liệu.

### 5.5.2.4 Cập nhật sách – `PUT /books/{id}` (Customer, Admin)

```powershell
$update = @{
  bookId = $BOOK_ID; name = "2020: The Apocalypse"; author = "Li Juan"; bookType = "Hardcover"
  condition = "Good"; genre = "Mystery, Thriller & Suspense"; publisher = "Astral Publishing"
  year = 2024; isbn = "6556784356"; summary = "Updated"; price = 4; quantity = 8
} | ConvertTo-Json

Invoke-WebRequest "$API/books/$BOOK_ID" -Method Put `
  -Headers @{ Authorization = $TOKEN } -ContentType "application/json" -Body $update
```

Kết quả: **204 No Content**; **404** nếu sách không tồn tại.

### 5.5.2.5 Kiểm thử phân quyền

| # | Kịch bản | Kết quả mong đợi |
|---|---|---|
| 1 | `POST /books` không có header `Authorization` | **401 Unauthorized** |
| 2 | `POST /books` với token của user nhóm **Admin** | **403 Forbidden** (chỉ Customer được thêm sách) |
| 3 | `PUT /books/{id}` với token **Admin** | **204 No Content** |
| 4 | `GET /books`, `GET /books/{id}` không có token | **200 OK** |
| 5 | Token hết hạn hoặc bị sửa | **403 Forbidden** (authorizer trả về Deny) |
| 6 | `POST /books` thiếu `name` hoặc `price = 0` | **400 Bad Request** kèm thông báo lỗi validate (FluentValidation) |

<!-- Ảnh minh hoạ: Postman 403 khi Admin gọi POST /books -->

### 5.5.2.6 Tổng kết

| Endpoint | Status thành công | Kết quả |
|---|---|---|
| `POST /books` | 201 | ⬜ |
| `GET /books/{id}` | 200 | ⬜ |
| `GET /books` | 200 | ⬜ |
| `PUT /books/{id}` | 204 | ⬜ |
| `GET /books/{id}/{fileName}` | 200 | ⬜ (xem 5.5.3) |

{{% notice tip %}}
Điền ✅ hoặc ❌ vào cột "Kết quả" theo lần kiểm thử thực tế của bạn và chèn ảnh chụp màn hình làm minh chứng.
{{% /notice %}}
