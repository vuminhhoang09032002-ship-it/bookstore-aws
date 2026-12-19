---
title : "Source Code Structure"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.3. </b> "
---

### 5.3.1 Project tree

```text
bookstore-aws/
├── BobsBookStore.sln                  # Solution with all projects
├── Directory.Build.props              # Central NuGet version management
├── cdk.json                           # CDK app configuration
├── cdk/src/
│   ├── AuthenticationStack/           # Stack 1: Cognito + SSM
│   ├── BookInventoryApiStack/         # Stack 2: API, Lambda, DynamoDB, S3...
│   │   ├── Api/                       # One construct per endpoint + Authorizer
│   │   ├── ImageValidation/           # ValidateImage, ResizeImage Lambda constructs
│   │   ├── ImageValidationConstruct.cs# Published S3, CloudFront, Step Functions, EventBridge
│   │   └── BookInventoryServiceStack.cs
│   └── SharedConstructs/              # Shared LambdaFunction, Api, EventPipe
├── src/BookInventory/
│   ├── BookInventory.Api/             # Lambda handlers for /books endpoints
│   ├── BookInventory.Authorization/   # Lambda Authorizer (Cognito JWT + Verified Permissions)
│   ├── BookInventory.ImageWorkflow/   # Image moderation and resize Lambdas
│   ├── BookInventory.Service/         # Business logic, ImageService (Rekognition)
│   ├── BookInventory.Repository/      # DynamoDB access
│   ├── BookInventory.Models/          # Book entity, DTOs
│   └── BookInventory.Common/          # Shared helpers, response builder
└── tests/BookInventory/
    ├── BookInventory.Api.UnitTests/
    ├── BookInventory.Service.UnitTests/
    └── BookInventory.Repository.IntegrationTests/  # Uses real DynamoDB
```

### 5.3.2 Key components

| Component | Description |
|---|---|
| `SharedConstructs/LambdaFunction.cs` | Shared construct for every Lambda: .NET 8 runtime, 1024 MB, X-Ray Active, 1-day log retention, SQS DLQ (`OnFailure`) |
| `SharedConstructs/Api.cs` | Wraps `RestApi` with `WithCognito()` (attach the Lambda authorizer) and `WithEndpoint()` (route + whether auth is required) |
| `BookInventoryServiceStack.cs` | Creates DynamoDB, the raw image bucket, 5 API Lambdas, the Verified Permissions policy store, the authorizer, the REST API, and least-privilege IAM via `GrantReadData`, `GrantWriteData`, `GrantPut`... |
| `ImageValidationConstruct.cs` | Published bucket, CloudFront + OAI, state machine and EventBridge rule |
| `BookInventory.Api/Functions.cs` | `[LambdaFunction]`, `[RestApi]` handlers using Lambda Annotations; input validation with FluentValidation |
| `BookInventory.Authorization/Functions.cs` | Reads the `Authorization` header, strips an optional `Bearer` prefix, calls `IsAuthorizedWithToken`, returns an Allow/Deny IAM policy |
| `BookInventory.Service/ImageService.cs` | Calls Rekognition `DetectModerationLabels` and compares against a banned-label list |

### 5.3.3 Authorization declared as configuration

Endpoint permissions are declared in CDK as a list; CDK then generates one Cedar policy per role:

```csharp
var apiAuthConfig = new List<ApiEndpointConfig>
{
    new() { Path = "/books/{id}/{fileName}", Method = "GET", AllowedRoles = new List<string> { "Customer" } },
    new() { Path = "/books/{id}",            Method = "PUT", AllowedRoles = new List<string> { "Customer", "Admin" } },
    new() { Path = "/books",                 Method = "POST", AllowedRoles = new List<string> { "Customer" } }
};
```

The generated Cedar policy for the `Customer` role looks like:

```text
permit(
    principal in BookInventoryApi::UserGroup::"<UserPoolId>|Customer",
    action in [BookInventoryApi::Action::"get /books/{id}/{fileName}",
               BookInventoryApi::Action::"put /books/{id}",
               BookInventoryApi::Action::"post /books"],
    resource
);
```

Changing permissions therefore only needs a config change and a redeploy, not a Lambda code change.

### 5.3.4 Build and run unit tests

```powershell
dotnet build BobsBookStore.sln
dotnet test tests/BookInventory/BookInventory.Service.UnitTests
dotnet test tests/BookInventory/BookInventory.Api.UnitTests
```

{{% notice note %}}
`BookInventory.Repository.IntegrationTests` calls real DynamoDB; it needs `AWS_PROFILE` / `AWS_REGION` and a deployed table (use a postfix environment, see 5.4.4).
{{% /notice %}}

### 5.3.5 Build and unit test results

The team ran the build and unit tests locally on **19 Dec 2026** (.NET SDK 8.0.400, Windows 11):

| Item | Result |
|---|---|
| `dotnet build BobsBookStore.sln` | ✅ Succeeded: **0 errors**, warnings only (mostly nullable references) |
| `BookInventory.Service.UnitTests` | ✅ **5/5** passed |
| `BookInventory.Api.UnitTests` | ✅ **22/22** passed |
| `BookInventory.Repository.IntegrationTests` | ⬜ Not run (needs real DynamoDB on AWS) |

Test groups in `BookInventory.Api.UnitTests`:

| Group | What it checks | Tests |
|---|---|---|
| `AddBook_*` | Valid add returns 201, invalid data 400, service error 500 | 3 |
| `GetBook_*` | Valid lookup 200, empty/null id 400, missing 404, service error 500 | 6 |
| `UpdateBook_*` | Valid update, invalid data 400, missing 404, service error 500 | 4 |
| `GetCoverPageUpload_*` | Presigned URL signed with the right `Content-Type` (`.jpg`, `.png`, `.PNG`) and default expiry; bad extension 400; missing book 404 | 6 |
| `CreateBookValidator_*`, `UpdateBookValidator_*` | Allow `quantity = 0`, reject negative values | 2 |
| `Response_ShouldHaveContentTypeAndCorsHeaders` | Responses carry `Content-Type` and CORS headers | 1 |

`BookInventory.Service.UnitTests` covers the service layer: add, valid/invalid update, and lookup by id with and without a result.

