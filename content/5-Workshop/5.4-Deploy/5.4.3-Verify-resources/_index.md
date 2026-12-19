---
title : "Kiểm tra tài nguyên và lấy Outputs"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.4.3. </b> "
---

### 5.4.3.1 Lấy Outputs của 2 stack

```powershell
aws cloudformation describe-stacks --stack-name AuthenticationStack `
  --query "Stacks[0].Outputs" --output table

aws cloudformation describe-stacks --stack-name BookInventoryServiceStack `
  --query "Stacks[0].Outputs" --output table
```

| Output | Stack | Dùng cho |
|---|---|---|
| `UserPoolId` | AuthenticationStack | Tạo user, đăng nhập Cognito |
| `ClientId` | AuthenticationStack | Lấy token (`admin-initiate-auth`), cấu hình frontend |
| `BookInventoryService-APIEndpointOutput` | BookInventoryServiceStack | URL gốc của API |
| `BookInventoryService-User-Pool-Id` / `-User-Pool-Client-Id` | BookInventoryServiceStack | Xác nhận stack 2 đọc đúng Cognito của stack 1 |

Tên miền CloudFront (`dxxxxxxxx.cloudfront.net`) xem ở **CloudFront → Distributions** hoặc tab **Resources** của stack.

<!-- Ảnh minh hoạ: CloudFormation tab Outputs của BookInventoryServiceStack (che Account ID) -->

### 5.4.3.2 Kiểm tra trên AWS Console

| Dịch vụ | Cần thấy |
|---|---|
| **API Gateway** | API `BookInventoryApi`, stage `prod`, các resource `/books`, `/books/{id}`, `/books/{id}/{fileName}`; method POST, PUT và GET `/{fileName}` gắn authorizer |
| **Lambda** | 8 function: `ListBook`, `SearchBook`, `AddBook`, `UpdateBook`, `GetCoverPageUploadApi`, `CognitoAuthorizer`, `ValidateImage`, `ResizeImage` |
| **DynamoDB** | Bảng `BookInventory`, tab **Indexes** có `GSI1` |
| **S3** | 2 bucket `bookinventoryservice-coverpage-images-...` và `bookinventoryservice-published-image-...` |
| **CloudFront** | 1 distribution có origin là bucket published |
| **Verified Permissions** | 1 policy store, identity source Cognito, 2 policy (Customer, Admin) |
| **Step Functions** | State machine `BookInventory-ImageValidation` |
| **EventBridge → Rules** | Rule `BookInventoryImageUpload-Rule`, target là state machine |
| **SQS** | Các queue `...FunctionDLQ` |

<!-- Ảnh minh hoạ: API Gateway resources -->
<!-- Ảnh minh hoạ: Danh sách Lambda functions -->
<!-- Ảnh minh hoạ: Verified Permissions policies -->
<!-- Ảnh minh hoạ: Step Functions graph của BookInventory-ImageValidation -->

### 5.4.3.3 Sơ đồ workflow kiểm duyệt ảnh

```text
Image-Size-Check ── size <= 0 ──────────────────────────────► Succeed
       │
       ▼
ValidateImage (Rekognition) ─► Image-Safe-Check ── unsafe ──► Fail
                                      │
                                      ▼
                        ResizeImage ─► Image-Resize-Check ── lỗi ──► Fail
                                              │
                                              ▼
                                  Delete-Image (S3 deleteObject) ─► Succeed
```
