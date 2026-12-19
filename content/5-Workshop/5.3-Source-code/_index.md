---
title : "Cấu trúc mã nguồn"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.3. </b> "
---

### 5.3.1 Cây thư mục dự án

```text
bookstore-aws/
├── BobsBookStore.sln                  # Solution chứa toàn bộ project
├── Directory.Build.props              # Quản lý version NuGet tập trung
├── cdk.json                           # Cấu hình CDK app
├── cdk/src/
│   ├── AuthenticationStack/           # Stack 1: Cognito + SSM
│   ├── BookInventoryApiStack/         # Stack 2: API, Lambda, DynamoDB, S3...
│   │   ├── Api/                       # Construct cho từng endpoint + Authorizer
│   │   ├── ImageValidation/           # Construct Lambda ValidateImage, ResizeImage
│   │   ├── ImageValidationConstruct.cs# S3 published, CloudFront, Step Functions, EventBridge
│   │   └── BookInventoryServiceStack.cs
│   └── SharedConstructs/              # LambdaFunction, Api, EventPipe dùng chung
├── src/BookInventory/
│   ├── BookInventory.Api/             # Lambda handler cho các endpoint /books
│   ├── BookInventory.Authorization/   # Lambda Authorizer (Cognito JWT + Verified Permissions)
│   ├── BookInventory.ImageWorkflow/   # Lambda kiểm duyệt và resize ảnh
│   ├── BookInventory.Service/         # Business logic, ImageService (Rekognition)
│   ├── BookInventory.Repository/      # Truy cập DynamoDB
│   ├── BookInventory.Models/          # Entity Book, DTO
│   └── BookInventory.Common/          # Tiện ích dùng chung, response builder
└── tests/BookInventory/
    ├── BookInventory.Api.UnitTests/
    ├── BookInventory.Service.UnitTests/
    └── BookInventory.Repository.IntegrationTests/  # Gọi DynamoDB thật
```

### 5.3.2 Các thành phần chính

| Thành phần | Mô tả |
|---|---|
| `SharedConstructs/LambdaFunction.cs` | Construct dùng chung cho mọi Lambda: runtime .NET 8, 1024 MB, X-Ray Active, log giữ 1 ngày, tự tạo SQS DLQ (`OnFailure`) |
| `SharedConstructs/Api.cs` | Bao bọc `RestApi`, thêm phương thức `WithCognito()` (gắn Lambda authorizer) và `WithEndpoint()` (khai báo route + có cần auth hay không) |
| `BookInventoryServiceStack.cs` | Tạo DynamoDB, bucket ảnh gốc, 5 Lambda API, policy store Verified Permissions, authorizer, REST API và cấp quyền IAM tối thiểu bằng `GrantReadData`, `GrantWriteData`, `GrantPut`... |
| `ImageValidationConstruct.cs` | Bucket published, CloudFront + OAI, state machine và EventBridge rule |
| `BookInventory.Api/Functions.cs` | Các handler `[LambdaFunction]`, `[RestApi]` dùng Lambda Annotations; validate dữ liệu bằng FluentValidation |
| `BookInventory.Authorization/Functions.cs` | Đọc header `Authorization`, bỏ tiền tố `Bearer` nếu có, gọi `IsAuthorizedWithToken`, trả về IAM policy Allow/Deny |
| `BookInventory.Service/ImageService.cs` | Gọi Rekognition `DetectModerationLabels`, so với danh sách nhãn cấm |

### 5.3.3 Phân quyền khai báo bằng cấu hình

Quyền của từng endpoint được khai báo trong CDK dưới dạng danh sách, sau đó CDK tự sinh policy Cedar cho từng role:

```csharp
var apiAuthConfig = new List<ApiEndpointConfig>
{
    new() { Path = "/books/{id}/{fileName}", Method = "GET", AllowedRoles = new List<string> { "Customer" } },
    new() { Path = "/books/{id}",            Method = "PUT", AllowedRoles = new List<string> { "Customer", "Admin" } },
    new() { Path = "/books",                 Method = "POST", AllowedRoles = new List<string> { "Customer" } }
};
```

Policy Cedar sinh ra cho role `Customer` có dạng:

```text
permit(
    principal in BookInventoryApi::UserGroup::"<UserPoolId>|Customer",
    action in [BookInventoryApi::Action::"get /books/{id}/{fileName}",
               BookInventoryApi::Action::"put /books/{id}",
               BookInventoryApi::Action::"post /books"],
    resource
);
```

Nhờ vậy, khi thay đổi quyền chỉ cần sửa cấu hình và deploy lại, không phải sửa code Lambda.

### 5.3.4 Build và chạy unit test

```powershell
dotnet build BobsBookStore.sln
dotnet test tests/BookInventory/BookInventory.Service.UnitTests
dotnet test tests/BookInventory/BookInventory.Api.UnitTests
```

{{% notice note %}}
`BookInventory.Repository.IntegrationTests` gọi DynamoDB thật, cần cấu hình `AWS_PROFILE` / `AWS_REGION` và một bảng đã được deploy (nên dùng môi trường postfix, xem 5.4.4).
{{% /notice %}}

<!-- Ảnh minh hoạ: kết quả dotnet build và dotnet test thành công -->

### 5.3.5 Kết quả build và unit test

Nhóm đã chạy build và unit test trên máy local ngày **19/12/2026** (.NET SDK 8.0.400, Windows 11):

| Hạng mục | Kết quả |
|---|---|
| `dotnet build BobsBookStore.sln` | ✅ Thành công: **0 lỗi**, có cảnh báo (chủ yếu nullable reference) |
| `BookInventory.Service.UnitTests` | ✅ **5/5** test pass |
| `BookInventory.Api.UnitTests` | ✅ **22/22** test pass |
| `BookInventory.Repository.IntegrationTests` | ⬜ Chưa chạy (cần DynamoDB thật trên AWS) |

Các nhóm test trong `BookInventory.Api.UnitTests`:

| Nhóm test | Nội dung kiểm tra | Số test |
|---|---|---|
| `AddBook_*` | Thêm sách hợp lệ trả 201, dữ liệu sai trả 400, lỗi service trả 500 | 3 |
| `GetBook_*` | Tìm sách hợp lệ trả 200, id rỗng/null trả 400, không tồn tại trả 404, lỗi service trả 500 | 6 |
| `UpdateBook_*` | Cập nhật hợp lệ, dữ liệu sai trả 400, không tồn tại trả 404, lỗi service trả 500 | 4 |
| `GetCoverPageUpload_*` | Presigned URL ký đúng `Content-Type` (`.jpg`, `.png`, `.PNG`) và thời hạn mặc định; đuôi file sai trả 400; sách không tồn tại trả 404 | 6 |
| `CreateBookValidator_*`, `UpdateBookValidator_*` | Cho phép `quantity = 0`, từ chối giá trị âm | 2 |
| `Response_ShouldHaveContentTypeAndCorsHeaders` | Response có header `Content-Type` và CORS | 1 |

`BookInventory.Service.UnitTests` kiểm tra lớp service: thêm sách, cập nhật sách hợp lệ/không hợp lệ, tìm sách theo id có/không có kết quả.

