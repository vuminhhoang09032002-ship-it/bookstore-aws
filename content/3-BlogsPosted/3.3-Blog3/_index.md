---
title : "Blog 3"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 3.3. </b> "
---

## Hạ tầng dưới dạng code với AWS CDK cho lập trình viên .NET

**Liên kết bài đăng:** *(cập nhật link bài đăng trên AWS Study Group)*

### Vì sao chọn CDK?

Với hơn 10 dịch vụ AWS, tạo tay trên console vừa chậm vừa dễ sai, lại không lặp lại được. **AWS CDK** cho phép viết hạ tầng bằng chính **C#**, cùng ngôn ngữ với code ứng dụng, có IntelliSense và kiểm tra kiểu lúc biên dịch. CDK sinh ra template CloudFormation và triển khai giúp mình.

### Chia stack

Dự án chia làm 2 stack:

- `AuthenticationStack`: Cognito user pool, app client, nhóm Admin/Customer. Ghi ID của user pool và client vào **SSM Parameter Store**.
- `BookInventoryServiceStack`: API Gateway, Lambda, DynamoDB, S3, CloudFront, Step Functions, EventBridge, Verified Permissions. Đọc thông tin Cognito từ SSM.

Chia như vậy giúp stack xác thực ít thay đổi được giữ ổn định, còn stack dịch vụ có thể deploy lại thường xuyên.

### Môi trường riêng cho từng thành viên

Đặt biến môi trường `STACK_POSTFIX` (ví dụ `-phuc`) thì tên stack và tài nguyên có hậu tố riêng, nhờ đó 3 thành viên deploy song song trên cùng một tài khoản mà không đè lên nhau. Môi trường có hậu tố dùng `RemovalPolicy.DESTROY` nên xoá sạch được; môi trường chính dùng `RETAIN` để không mất dữ liệu.

### Các lệnh hay dùng

```
cdk bootstrap            # chuẩn bị tài khoản/region lần đầu
cdk synth                # sinh template CloudFormation
cdk diff                 # xem thay đổi trước khi deploy
cdk deploy <Stack>       # triển khai
cdk destroy <Stack>      # xoá
```

### Bài học

- Luôn chạy `cdk diff` trước khi deploy để tránh thay thế tài nguyên ngoài ý muốn.
- Tài nguyên có `RETAIN` (bucket S3, bảng DynamoDB) vẫn còn sau `cdk destroy`, phải xoá thủ công.
- Gắn tag `Project` cho cả app để lọc chi phí trong Cost Explorer.
