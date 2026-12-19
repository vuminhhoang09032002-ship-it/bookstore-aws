---
title : "Môi trường riêng với postfix"
date : 2026-12-16
weight : 4
chapter : false
pre : " <b> 5.4.4. </b> "
---

### 5.4.4.1 Ý tưởng

Khi nhiều lập trình viên cùng phát triển, mỗi người có thể tạo một **bộ tài nguyên riêng** để thử nghiệm mà không ảnh hưởng môi trường chung. Dự án hỗ trợ việc này qua biến môi trường `STACK_POSTFIX`: mọi tên stack, bảng, bucket, Lambda, tham số SSM đều được gắn thêm hậu tố.

Nên dùng hậu tố ngắn 2–3 ký tự, ví dụ `-ab`.

### 5.4.4.2 Deploy môi trường postfix

```powershell
$Env:STACK_POSTFIX = "-ab"
cdk deploy AuthenticationStack$Env:STACK_POSTFIX --require-approval=never `
  --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
cdk deploy BookInventoryServiceStack$Env:STACK_POSTFIX --require-approval=never `
  --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

Kết quả: hai stack `AuthenticationStack-ab`, `BookInventoryServiceStack-ab`, bảng `BookInventory-ab`, tham số `/bookstore/authentication/user-pool-id-ab`...

### 5.4.4.3 Khác biệt về RemovalPolicy

| Môi trường | Bucket S3, bảng DynamoDB, state machine | Ý nghĩa |
|---|---|---|
| Không có postfix (chung) | `RemovalPolicy.RETAIN` | Dữ liệu còn lại sau khi xoá stack, tránh mất dữ liệu thật |
| Có postfix (cá nhân) | `RemovalPolicy.DESTROY` | Xoá stack là xoá sạch, phù hợp môi trường tạm |

{{% notice tip %}}
Sau khi kiểm thử xong tính năng và merge code, hãy `cdk destroy` hai stack postfix để không phát sinh chi phí.
{{% /notice %}}
