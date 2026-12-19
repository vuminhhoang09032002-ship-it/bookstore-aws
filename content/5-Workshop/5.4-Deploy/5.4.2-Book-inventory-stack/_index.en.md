---
title : "Deploy BookInventoryServiceStack"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.4.2. </b> "
---

### 5.4.2.1 What the stack contains

| Group | Resource | Main configuration |
|---|---|---|
| Data | DynamoDB `BookInventory` | PK `BookId`, on-demand, GSI1 (`GSI1PK`, `GSI1SK`), `RETAIN` without a postfix |
| Storage | S3 `bookinventoryservice-coverpage-images-<account>-<region>` | Versioning, EventBridge notifications enabled |
| Storage | S3 `bookinventoryservice-published-image-<account>-<region>` | Block all public access, versioning, CORS for GET/HEAD |
| CDN | CloudFront distribution | Origin is the published bucket via OAI, GET/HEAD only |
| Auth | Verified Permissions policy store | `STRICT` validation, `BookInventoryApi` schema, Cognito identity source |
| Auth | Lambda `CognitoAuthorizer` | `verifiedpermissions:IsAuthorizedWithToken` on the policy store |
| API | API Gateway `BookInventoryApi` | REST, Regional, stage `prod`, CORS, JSON access logs, X-Ray, INFO logging |
| Compute | 5 API Lambdas + 2 image Lambdas | .NET 8, 1024 MB, X-Ray, SQS DLQ |
| Workflow | Step Functions `BookInventory-ImageValidation` | X-Ray tracing |
| Events | EventBridge rule `BookInventoryImageUpload-Rule` | Matches `Object Created`, `.png`, `.jpg` suffixes |

CDK grants each Lambda least-privilege IAM permissions:

| Lambda | Permissions |
|---|---|
| `SearchBook`, `ListBook` | Read DynamoDB |
| `AddBook` | Write DynamoDB |
| `UpdateBook` | Read + write DynamoDB |
| `GetCoverPageUploadApi` | Read DynamoDB, `PutObject` to the raw image bucket |
| ValidateImage | Read raw image bucket, `rekognition:DetectModerationLabels` |
| ResizeImage | Read raw image bucket, read/write published bucket |

### 5.4.2.2 Steps

1. Preview the changes (optional):

   ```powershell
   cdk diff BookInventoryServiceStack `
     --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
   ```

2. Deploy the stack:

   ```powershell
   cdk deploy BookInventoryServiceStack --require-approval=never `
     --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
   ```

3. CDK packages the .NET code for the 8 Lambdas, uploads them to the `CDKToolkit` asset bucket, then creates the stack. The first deploy takes about **5–10 minutes**, mostly for the CloudFront distribution.

4. When done, the terminal prints the outputs; the key one is `BookInventoryService-APIEndpointOutput`:

   ```text
   https://<api-id>.execute-api.ap-southeast-1.amazonaws.com/prod/
   ```

{{% notice warning %}}
`Parameter /bookstore/authentication/... not found` means `AuthenticationStack` is not deployed, or the two stacks use different `STACK_POSTFIX` values.
{{% /notice %}}
