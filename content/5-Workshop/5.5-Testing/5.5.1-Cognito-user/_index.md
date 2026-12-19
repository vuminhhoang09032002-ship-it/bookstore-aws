---
title : "Tạo người dùng Cognito và lấy token"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.5.1. </b> "
---

### 5.5.1.1 Tạo người dùng

```powershell
$POOL   = "<UserPoolId>"
$CLIENT = "<ClientId>"

aws cognito-idp admin-create-user --user-pool-id $POOL --username john@example.com `
  --user-attributes Name="given_name",Value="john" Name="family_name",Value="smith"

aws cognito-idp admin-set-user-password --user-pool-id $POOL --username john@example.com `
  --password "Passw0rd1" --permanent
```

Mật khẩu phải có ít nhất 6 ký tự, gồm chữ thường và số (theo password policy của user pool).

### 5.5.1.2 Gán role cho người dùng

**Cách 1 – CLI:**

```powershell
aws cognito-idp admin-add-user-to-group --user-pool-id $POOL --username john@example.com --group-name Customer
```

**Cách 2 – Console:**

1. Mở **Amazon Cognito → User pools → book-store-users**.
2. Chọn tab **Users**, bấm vào user `john@example.com`.
3. Ở mục **Group memberships**, chọn **Add user to group** và chọn `Customer`.

<!-- Ảnh minh hoạ: Cognito user john@example.com, Group memberships = Customer -->

Để kiểm thử phân quyền, nên tạo thêm user thứ hai (ví dụ `admin@example.com`) thuộc nhóm `Admin`.

### 5.5.1.3 Lấy access token

```powershell
$TOKEN = aws cognito-idp admin-initiate-auth --user-pool-id $POOL --client-id $CLIENT `
  --auth-flow ADMIN_NO_SRP_AUTH `
  --auth-parameters USERNAME=john@example.com,PASSWORD=Passw0rd1 `
  --query "AuthenticationResult.AccessToken" --output text
```

{{% notice note %}}
API Gateway chuyển **access token** cho Lambda Authorizer, và authorizer dùng Verified Permissions để phân quyền. Gửi token trong header `Authorization` **không cần** chữ `Bearer` (authorizer vẫn tự bỏ tiền tố này nếu có). Token hết hạn sau **1 giờ**.
{{% /notice %}}
