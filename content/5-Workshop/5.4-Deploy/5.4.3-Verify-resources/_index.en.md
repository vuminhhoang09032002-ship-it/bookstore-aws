---
title : "Verify Resources and Retrieve Outputs"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.4.3. </b> "
---

### 5.4.3.1 Retrieve the outputs of both stacks

```powershell
aws cloudformation describe-stacks --stack-name AuthenticationStack `
  --query "Stacks[0].Outputs" --output table

aws cloudformation describe-stacks --stack-name BookInventoryServiceStack `
  --query "Stacks[0].Outputs" --output table
```

| Output | Stack | Used for |
|---|---|---|
| `UserPoolId` | AuthenticationStack | Create users, Cognito sign-in |
| `ClientId` | AuthenticationStack | Get tokens (`admin-initiate-auth`), frontend config |
| `BookInventoryService-APIEndpointOutput` | BookInventoryServiceStack | API base URL |
| `BookInventoryService-User-Pool-Id` / `-User-Pool-Client-Id` | BookInventoryServiceStack | Confirms stack 2 reads stack 1's Cognito |

Find the CloudFront domain (`dxxxxxxxx.cloudfront.net`) under **CloudFront → Distributions** or the stack's **Resources** tab.

### 5.4.3.2 Check in the AWS Console

| Service | Expected |
|---|---|
| **API Gateway** | API `BookInventoryApi`, stage `prod`, resources `/books`, `/books/{id}`, `/books/{id}/{fileName}`; POST, PUT and GET `/{fileName}` use the authorizer |
| **Lambda** | 8 functions: `ListBook`, `SearchBook`, `AddBook`, `UpdateBook`, `GetCoverPageUploadApi`, `CognitoAuthorizer`, `ValidateImage`, `ResizeImage` |
| **DynamoDB** | Table `BookInventory`, **Indexes** tab shows `GSI1` |
| **S3** | 2 buckets `bookinventoryservice-coverpage-images-...` and `bookinventoryservice-published-image-...` |
| **CloudFront** | 1 distribution whose origin is the published bucket |
| **Verified Permissions** | 1 policy store, Cognito identity source, 2 policies (Customer, Admin) |
| **Step Functions** | State machine `BookInventory-ImageValidation` |
| **EventBridge → Rules** | Rule `BookInventoryImageUpload-Rule` targeting the state machine |
| **SQS** | `...FunctionDLQ` queues |

### 5.4.3.3 Image moderation workflow

```text
Image-Size-Check ── size <= 0 ──────────────────────────────► Succeed
       │
       ▼
ValidateImage (Rekognition) ─► Image-Safe-Check ── unsafe ──► Fail
                                      │
                                      ▼
                        ResizeImage ─► Image-Resize-Check ── error ──► Fail
                                              │
                                              ▼
                                  Delete-Image (S3 deleteObject) ─► Succeed
```
