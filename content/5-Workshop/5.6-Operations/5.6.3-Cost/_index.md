---
title : "Theo dõi chi phí"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.6.3. </b> "
---

### 5.6.3.1 Chi phí theo dịch vụ

Kiến trúc serverless tính tiền **theo mức sử dụng**, nên khi không có request thì gần như không tốn phí. Với lưu lượng thử nghiệm của workshop, phần lớn nằm trong **AWS Free Tier**:

| Dịch vụ | Cách tính phí | Ghi chú |
|---|---|---|
| Lambda | Số request + GB-giây | Free Tier 1 triệu request/tháng |
| API Gateway (REST) | Số request | Free Tier 1 triệu request/tháng trong 12 tháng đầu |
| DynamoDB on-demand | Số read/write request + dung lượng | Không tốn phí khi không có request |
| S3 | Dung lượng + request | Bucket có versioning, phiên bản cũ vẫn tính dung lượng |
| CloudFront | Data transfer + request | Free Tier 1 TB/tháng |
| Rekognition | Số ảnh phân tích | Tốn phí nhất khi upload nhiều ảnh |
| Step Functions (Standard) | Số state transition | Mỗi ảnh khoảng 5–7 transition |
| Cognito | Số MAU | Free Tier cho người dùng của user pool |
| Verified Permissions | Số authorization request | Mỗi request cần quyền gọi 1 lần |
| CloudWatch / X-Ray | Dung lượng log, số trace | Log chỉ giữ 1 ngày nên rất nhỏ |

{{% notice note %}}
Mức Free Tier phụ thuộc loại tài khoản (tài khoản tạo từ 15/07/2025 dùng gói Free Tier theo credit). Hãy kiểm tra trang [AWS Free Tier](https://aws.amazon.com/free/) và [AWS Pricing Calculator](https://calculator.aws/) cho tài khoản của bạn.
{{% /notice %}}

### 5.6.3.2 Tạo AWS Budget

1. Mở **Billing and Cost Management → Budgets → Create budget**.
2. Chọn **Customize (advanced)** → **Cost budget**.
3. Đặt tên `Bookstore-Monthly-Budget`, chu kỳ **Monthly**, số tiền **10 USD**.
4. Thêm cảnh báo:
   - Chi phí **thực tế** vượt **50%** (5 USD).
   - Chi phí **thực tế** vượt **80%** (8 USD).
   - Chi phí **dự báo** vượt **100%** (10 USD).
5. Nhập email nhận cảnh báo và bấm **Create budget**.

<!-- Ảnh minh hoạ: AWS Budgets với 3 ngưỡng cảnh báo -->

{{% notice tip %}}
Có thể thêm tag (ví dụ `Project=Bookstore`) cho toàn bộ tài nguyên bằng `Tags.Of(app).Add("Project", "Bookstore")` trong `Program.cs` của CDK, sau đó lọc Budget và Cost Explorer theo tag này.
{{% /notice %}}
