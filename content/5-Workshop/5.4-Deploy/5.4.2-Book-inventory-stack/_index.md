---
title : "Deploy BookInventoryServiceStack"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.4.2. </b> "
---

### 5.4.2.1 Nội dung stack

| Nhóm | Tài nguyên | Cấu hình chính |
|---|---|---|
| Dữ liệu | DynamoDB `BookInventory` | PK `BookId`, on-demand, GSI1 (`GSI1PK`, `GSI1SK`), `RETAIN` khi không có postfix |
| Lưu trữ | S3 `bookinventoryservice-coverpage-images-<account>-<region>` | Versioning, bật EventBridge notification |
| Lưu trữ | S3 `bookinventoryservice-published-image-<account>-<region>` | Block all public access, versioning, CORS cho GET/HEAD |
| CDN | CloudFront distribution | Origin là bucket published qua OAI, chỉ cho phép GET/HEAD |
| Xác thực | Verified Permissions policy store | Validation mode `STRICT`, schema `BookInventoryApi`, identity source là Cognito |
| Xác thực | Lambda `CognitoAuthorizer` | Có quyền `verifiedpermissions:IsAuthorizedWithToken` trên policy store |
| API | API Gateway `BookInventoryApi` | REST, Regional, stage `prod`, CORS, access log JSON, X-Ray, log level INFO |
| Xử lý | 5 Lambda API + 2 Lambda xử lý ảnh | .NET 8, 1024 MB, X-Ray, SQS DLQ |
| Workflow | Step Functions `BookInventory-ImageValidation` | Có X-Ray tracing |
| Sự kiện | EventBridge rule `BookInventoryImageUpload-Rule` | Lọc `Object Created`, đuôi `.png`, `.jpg` |

Quyền IAM của từng Lambda được CDK cấp tối thiểu:

| Lambda | Quyền |
|---|---|
| `SearchBook`, `ListBook` | Đọc DynamoDB |
| `AddBook` | Ghi DynamoDB |
| `UpdateBook` | Đọc + ghi DynamoDB |
| `GetCoverPageUploadApi` | Đọc DynamoDB, `PutObject` vào bucket ảnh gốc |
| ValidateImage | Đọc bucket ảnh gốc, `rekognition:DetectModerationLabels` |
| ResizeImage | Đọc bucket ảnh gốc, đọc/ghi bucket published |

### 5.4.2.2 Các bước thực hiện

1. Xem trước các thay đổi (tuỳ chọn):

   ```powershell
   cdk diff BookInventoryServiceStack `
     --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
   ```

2. Deploy stack:

   ```powershell
   cdk deploy BookInventoryServiceStack --require-approval=never `
     --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
   ```

3. CDK sẽ đóng gói mã .NET cho 8 Lambda, upload lên bucket asset của `CDKToolkit`, rồi tạo stack. Lần đầu mất khoảng **5–10 phút**, phần lâu nhất là tạo CloudFront distribution.

4. Khi hoàn tất, terminal hiển thị các output, quan trọng nhất là `BookInventoryService-APIEndpointOutput` có dạng:

   ```text
   https://<api-id>.execute-api.ap-southeast-1.amazonaws.com/prod/
   ```

<!-- Ảnh minh hoạ: terminal cdk deploy BookInventoryServiceStack thành công kèm Outputs -->

{{% notice warning %}}
Nếu gặp lỗi `Parameter /bookstore/authentication/... not found`, nghĩa là `AuthenticationStack` chưa được deploy, hoặc giá trị `STACK_POSTFIX` của hai stack không giống nhau.
{{% /notice %}}
