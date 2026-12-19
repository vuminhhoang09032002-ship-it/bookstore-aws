---
title : "Giới thiệu"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.1. </b> "
---

## Bài toán: Hiện đại hoá ứng dụng .NET monolith sang kiến trúc serverless trên AWS

*Bob's Used Books* ban đầu là một ứng dụng ASP.NET monolith: toàn bộ chức năng (kho sách, đơn hàng, người dùng...) nằm trong một ứng dụng duy nhất, chạy trên máy chủ và cơ sở dữ liệu quan hệ. Mô hình này khó mở rộng từng phần, tốn chi phí khi không có tải và mọi thay đổi nhỏ đều phải deploy lại cả hệ thống.

Dự án **Bob's Used Bookstore Serverless** giải quyết bài toán theo hướng:

- **Tách microservice**: bước đầu tiên là tách nghiệp vụ **BookInventory** (quản lý sách) thành một service độc lập.
- **Serverless hoàn toàn**: không quản lý máy chủ, không VPC/EC2; chỉ trả tiền theo số request.
- **Infrastructure as Code**: toàn bộ tài nguyên được định nghĩa bằng **AWS CDK (C#)**, cùng ngôn ngữ với ứng dụng.
- **Bảo mật theo vai trò**: xác thực bằng **Amazon Cognito**, phân quyền tách khỏi code bằng **Amazon Verified Permissions** (ngôn ngữ chính sách Cedar).
- **Xử lý bất đồng bộ theo sự kiện**: ảnh bìa sách được kiểm duyệt bằng **Amazon Rekognition** và resize tự động qua **EventBridge + Step Functions**.

## Kiến trúc hệ thống

### Kiến trúc tổng thể

![Kiến trúc tổng thể](/images/5-Workshop/architecture.png?featherlight=false&width=90pc)

#### Lớp xác thực (Authentication)
- **Amazon Cognito User Pool** `book-store-users`: đăng nhập bằng email, mật khẩu tối thiểu 6 ký tự gồm chữ thường và số.
- **App client** `api-login`: hỗ trợ luồng `ADMIN_NO_SRP_AUTH`, `USER_SRP_AUTH`, OAuth (Authorization code, Implicit). Token có hiệu lực 1 giờ.
- 2 nhóm người dùng: **Admin** và **Customer**.
- Thông tin User Pool được ghi vào **SSM Parameter Store** (`/bookstore/authentication/user-pool-id`, `/bookstore/authentication/user-pool-client-id`) để stack thứ hai đọc lại.

#### Lớp API và phân quyền
- **Amazon API Gateway** (REST API, endpoint Regional, stage `prod`), bật CORS, access log dạng JSON và X-Ray tracing.
- **Lambda Authorizer** nhận access token từ header `Authorization`, lấy username từ JWT, sau đó gọi **Amazon Verified Permissions** (`IsAuthorizedWithToken`) để quyết định Allow/Deny.
- **Amazon Verified Permissions** lưu policy store (schema `BookInventoryApi`) và một policy Cedar cho mỗi role. Cognito User Pool được khai báo làm *identity source*, nhóm Cognito được ánh xạ thành `UserGroup`.

#### Lớp xử lý (Lambda .NET 8)
Mỗi endpoint là một Lambda riêng, viết bằng **Lambda Annotations Framework** và **AWS Lambda Powertools** (Logging, Metrics, Tracing), bộ nhớ 1024 MB, mỗi function có một **SQS Dead-Letter Queue** riêng.

| Endpoint | Lambda | Quyền truy cập |
|---|---|---|
| `GET /books` | `ListBook` | Công khai |
| `GET /books/{id}` | `SearchBook` | Công khai |
| `POST /books` | `AddBook` | `Customer` |
| `PUT /books/{id}` | `UpdateBook` | `Customer`, `Admin` |
| `GET /books/{id}/{fileName}` | `GetCoverPageUploadApi` (tạo presigned URL) | `Customer` |

#### Lớp dữ liệu
- **Amazon DynamoDB** bảng `BookInventory`, partition key `BookId`, chế độ **PAY_PER_REQUEST**.
- **GSI1**: `GSI1PK` là tháng cập nhật gần nhất (`yyyyMM`), `GSI1SK` là `BookId`, giúp liệt kê sách theo thời gian cập nhật và phân trang bằng cursor.

#### Lớp lưu trữ và xử lý ảnh
- **S3 bucket ảnh gốc** `bookinventoryservice-coverpage-images-<account>-<region>` (bật versioning, gửi sự kiện sang EventBridge).
- **S3 bucket ảnh đã duyệt** `bookinventoryservice-published-image-<account>-<region>` (chặn public access hoàn toàn).
- **Amazon CloudFront** đọc bucket ảnh đã duyệt qua **Origin Access Identity (OAI)**.
- **EventBridge rule** `BookInventoryImageUpload-Rule` chỉ bắt sự kiện `Object Created` với đuôi `.png/.PNG/.jpg/.JPG`.
- **Step Functions** `BookInventory-ImageValidation` điều phối: kiểm tra kích thước → kiểm duyệt bằng Rekognition → resize 400x600 → ghi sang bucket published → xoá ảnh gốc.

## Các luồng chính

### Luồng request của người dùng

Client → **Cognito** (lấy access token) → **API Gateway** → **Lambda Authorizer** → **Verified Permissions** (Allow/Deny) → **Lambda** nghiệp vụ → **DynamoDB**

1. Người dùng đăng nhập Cognito và nhận access token (JWT).
2. Client gọi API, gửi token trong header `Authorization` (không có tiền tố `Bearer`).
3. Với endpoint cần quyền, API Gateway gọi Lambda Authorizer. Authorizer hỏi Verified Permissions xem nhóm của người dùng có được thực hiện action `"<method> <path>"` hay không.
4. Nếu được phép, Lambda nghiệp vụ đọc/ghi DynamoDB và trả kết quả JSON.

### Luồng upload và kiểm duyệt ảnh bìa

Client → `GET /books/{id}/{fileName}` → **Presigned URL** (hết hạn sau 5 phút) → **PUT ảnh lên S3** → **EventBridge** → **Step Functions** → **Rekognition** → **Lambda resize** → **S3 published** → **CloudFront**

1. Customer xin presigned URL cho một cuốn sách, ảnh được lưu dưới thư mục `{bookId}/`.
2. Client upload ảnh trực tiếp lên S3 bằng presigned URL (không đi qua Lambda).
3. S3 phát sự kiện `Object Created` sang EventBridge, rule khởi chạy state machine.
4. Lambda `ValidateImage` gọi `DetectModerationLabels`. Nếu ảnh có nhãn thuộc nhóm cấm (Explicit Nudity, Violence, Drugs, Hate Symbols...), workflow kết thúc ở trạng thái **Fail** và ảnh được giữ lại để kiểm tra thủ công.
5. Nếu ảnh an toàn, Lambda `ResizeImage` (Magick.NET) resize ảnh về 400x600 và ghi sang bucket published với đúng `Content-Type`.
6. Step Functions gọi trực tiếp S3 API `deleteObject` để xoá ảnh gốc, rồi kết thúc **Succeed**. Ảnh được phân phối qua CloudFront.

### Giám sát (Observability)

- **CloudWatch Logs**: log JSON có cấu trúc từ Powertools cho mỗi Lambda, access log của API Gateway.
- **CloudWatch Metrics**: metric tuỳ chỉnh (ví dụ cold start) theo namespace của từng service.
- **AWS X-Ray**: tracing xuyên suốt API Gateway → Lambda → DynamoDB/S3/Verified Permissions, và cả state machine.
- **SQS DLQ**: mỗi Lambda có một hàng đợi nhận sự kiện xử lý thất bại khi gọi bất đồng bộ.

## Các dịch vụ AWS sử dụng

| Dịch vụ | Mục đích |
|---|---|
| AWS CDK / AWS CloudFormation | Định nghĩa và triển khai hạ tầng bằng C# |
| Amazon Cognito | User pool, nhóm Admin/Customer, cấp JWT |
| Amazon Verified Permissions | Phân quyền theo chính sách Cedar, tách khỏi code |
| Amazon API Gateway | REST API, CORS, access log, tracing |
| AWS Lambda (.NET 8) | Xử lý API, authorizer, kiểm duyệt và resize ảnh |
| Amazon DynamoDB | Lưu dữ liệu sách, GSI phục vụ phân trang |
| Amazon S3 | Lưu ảnh bìa gốc và ảnh đã duyệt |
| Amazon CloudFront | CDN phân phối ảnh đã duyệt |
| Amazon EventBridge | Nhận sự kiện upload ảnh từ S3 |
| AWS Step Functions | Điều phối workflow kiểm duyệt ảnh |
| Amazon Rekognition | Phát hiện nội dung không phù hợp trong ảnh |
| AWS Systems Manager Parameter Store | Chia sẻ thông tin Cognito giữa 2 stack |
| Amazon SQS | Dead-letter queue cho từng Lambda |
| Amazon CloudWatch | Log, metric |
| AWS X-Ray | Distributed tracing |
| AWS IAM | Role và quyền tối thiểu cho từng Lambda (CDK `Grant*`) |
