---
title : "Deploy AuthenticationStack"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.4.1. </b> "
---

### 5.4.1.1 Nội dung stack

`AuthenticationStack` tạo các tài nguyên xác thực:

| Tài nguyên | Cấu hình |
|---|---|
| Cognito User Pool `book-store-users` | Cho phép tự đăng ký, đăng nhập bằng email, tự xác minh email; bắt buộc `given_name`, `family_name`; thuộc tính tuỳ chỉnh `user_id`; khôi phục tài khoản qua email |
| Password policy | Tối thiểu 6 ký tự, có chữ thường và số |
| App client `api-login` | Không có client secret; luồng `AdminUserPassword`, `Custom`, `UserSrp`; OAuth scope `openid`, `email`, `profile`; access/ID/refresh token 1 giờ |
| User group | `Admin` (precedence 123), `Customer` (precedence 124) |
| SSM Parameter | `/bookstore/authentication/user-pool-id` (ARN của user pool), `/bookstore/authentication/user-pool-client-id` |
| Outputs | `UserPoolId`, `ClientId` |

### 5.4.1.2 Các bước thực hiện

1. Mở PowerShell tại thư mục gốc dự án (chứa `BobsBookStore.sln`) và build solution:

   ```powershell
   dotnet build BobsBookStore.sln
   ```

2. (Tuỳ chọn) Xem trước CloudFormation template mà CDK sinh ra:

   ```powershell
   cdk synth AuthenticationStack --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
   ```

3. Deploy stack:

   ```powershell
   cdk deploy AuthenticationStack --require-approval=never `
     --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
   ```

4. Chờ đến khi terminal hiển thị `✅ AuthenticationStack` kèm 2 output `UserPoolId` và `ClientId`. Ghi lại hai giá trị này.

<!-- Ảnh minh hoạ: terminal cdk deploy AuthenticationStack thành công kèm Outputs -->

### 5.4.1.3 Kiểm tra

- **CloudFormation → Stacks**: `AuthenticationStack` ở trạng thái `CREATE_COMPLETE`.
- **Amazon Cognito → User pools**: có user pool `book-store-users`, tab **Groups** có `Admin` và `Customer`.
- **Systems Manager → Parameter Store**: có 2 tham số `/bookstore/authentication/...`.

<!-- Ảnh minh hoạ: Cognito user pool book-store-users, tab Groups -->
<!-- Ảnh minh hoạ: Parameter Store với 2 tham số /bookstore/authentication -->
