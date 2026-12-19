---
title : "Blog 1"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 3.1. </b> "
---

## Phân quyền API serverless bằng Amazon Verified Permissions và Cedar

**Liên kết bài đăng:** *(cập nhật link bài đăng trên AWS Study Group)*

### Vấn đề

Trong ứng dụng truyền thống, quy tắc phân quyền thường nằm rải rác trong code: chỗ này kiểm tra `IsAdmin`, chỗ kia kiểm tra chủ sở hữu. Khi quy tắc thay đổi, phải sửa nhiều nơi và triển khai lại. Rất khó trả lời câu hỏi đơn giản: *"Ai được làm gì?"*

### Cách làm trong dự án Bob's Used Bookstore

Nhóm tách phân quyền thành 3 lớp:

1. **Amazon Cognito** xác thực người dùng và phát hành JWT. Nhóm của người dùng nằm trong claim `cognito:groups` (Admin hoặc Customer).
2. **Lambda authorizer** (kiểu REQUEST) của API Gateway đọc header `Authorization`, phương thức HTTP và đường dẫn, rồi kiểm tra chữ ký JWT.
3. **Amazon Verified Permissions** lưu các chính sách viết bằng **Cedar**. Authorizer gửi câu hỏi *"principal này có được thực hiện action này trên resource này không?"* và nhận về Allow hoặc Deny.

Chính sách Cedar mà CDK sinh ra cho nhóm Customer (mỗi vai trò một chính sách):

```
permit(
  principal in BookInventoryApi::UserGroup::"<userPoolId>|Customer",
  action in [BookInventoryApi::Action::"post /books",
             BookInventoryApi::Action::"put /books/{id}",
             BookInventoryApi::Action::"get /books/{id}/{fileName}"],
  resource
);
```

### Kết quả

| Tình huống | Kết quả |
|---|---|
| Không gửi header `Authorization` | API Gateway trả **401** |
| Token sai hoặc hết hạn | Authorizer trả Deny → **403** |
| Admin gọi `POST /books` | Không có chính sách cho phép → **403** |
| Customer gọi `POST /books` | Allow → **201** |

### Bài học

- Quy tắc phân quyền nằm một chỗ, đọc được như văn bản, dễ review.
- Thêm vai trò mới chỉ cần thêm chính sách, không phải sửa Lambda nghiệp vụ.
- Nên đưa `httpMethod` và `path` vào identity source của authorizer, nếu không API Gateway sẽ cache kết quả của request trước cho request sau có đường dẫn khác.
