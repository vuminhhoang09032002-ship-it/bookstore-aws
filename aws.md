# Kết nối dự án với AWS

Tài liệu này hướng dẫn cách đưa **Bob's Used Bookstore Serverless** lên tài khoản AWS của bạn: chuẩn bị máy, cấu hình thông tin đăng nhập, deploy bằng CDK, kiểm tra và dọn dẹp.

> **Lưu ý về kiến trúc:** dự án này là **serverless** (Lambda, API Gateway, DynamoDB, Cognito, S3, Step Functions), toàn bộ hạ tầng được tạo bằng **AWS CDK (C#)**. Dự án **không** dùng VPC, ECS/Fargate, ECR, ALB hay RDS MySQL. Vì vậy bạn **không cần** tạo tay các tài nguyên đó; xem thêm mục 9.

---

## 1. Dự án tạo những gì trên AWS

Có 2 stack CloudFormation, phải deploy theo thứ tự:

| Thứ tự | Stack | Mã nguồn | Tài nguyên tạo ra |
|---|---|---|---|
| 1 | `AuthenticationStack` | [cdk/src/AuthenticationStack](cdk/src/AuthenticationStack/AuthenticationStack.cs) | Cognito User Pool `book-store-users`, app client `api-login`, 2 group `Admin` và `Customer`, 2 tham số SSM: `/bookstore/authentication/user-pool-id` và `/bookstore/authentication/user-pool-client-id` |
| 2 | `BookInventoryServiceStack` | [cdk/src/BookInventoryApiStack](cdk/src/BookInventoryApiStack/BookInventoryServiceStack.cs) | DynamoDB `BookInventory` (có GSI1), S3 bucket ảnh bìa gốc `bookinventory-coverpage-images-<account>-<region>`, S3 bucket ảnh đã duyệt `bookinventory-published-image-<account>-<region>`, các Lambda .NET 8 (512 MB), API Gateway REST (regional), Lambda authorizer (kiểm tra token Cognito và group theo bảng quyền), Step Functions kiểm duyệt ảnh bằng Rekognition, EventBridge rule, SQS DLQ cho mỗi Lambda, log và X-Ray |

Stack 2 đọc thông tin Cognito từ SSM Parameter Store do stack 1 ghi, nên **stack 1 phải deploy trước**.

### Khác với bản gốc (để chạy được trên tài khoản AWS mới / Free plan)

| Thay đổi | Lý do | File |
|---|---|---|
| Bỏ **Amazon Verified Permissions**. Lambda authorizer tự xác thực chữ ký token Cognito và so `cognito:groups` với bảng quyền `apiAuthConfig` (truyền qua biến môi trường `ROLE_PERMISSIONS`) | Free plan không dùng được Verified Permissions (`needs a subscription for the service`) | [Functions.cs](src/BookInventory/BookInventory.Authorization/Functions.cs), [BookInventoryServiceStack.cs](cdk/src/BookInventoryApiStack/BookInventoryServiceStack.cs) |
| Bỏ **CloudFront** cho bucket ảnh đã duyệt | Tài khoản mới phải được AWS Support xác minh mới tạo được CloudFront | [ImageValidationConstruct.cs](cdk/src/BookInventoryApiStack/ImageValidationConstruct.cs) |
| Lambda mặc định **512 MB** (trước là 1024) | Tài khoản mới bị giới hạn `MemorySize <= 512` | [LambdaFunction.cs](cdk/src/SharedConstructs/LambdaFunction.cs) |
| Tên bucket dùng tiền tố `bookinventory-` (trước là `bookinventoryservice-`) | Với region dài như `ap-southeast-1`, tên cũ vượt 63 ký tự | [BookInventoryServiceStack.cs](cdk/src/BookInventoryApiStack/BookInventoryServiceStack.cs), [ImageValidationConstruct.cs](cdk/src/BookInventoryApiStack/ImageValidationConstruct.cs) |
| Bỏ qua annotation X-Ray khi giá trị `null` | `GET /books` trang đầu (không có cursor) trả về 502 | [StringExtensions.cs](src/BookInventory/BookInventory.Api/Extensions/StringExtensions.cs) |

Khi tài khoản đã lên Paid plan và được xác minh, có thể lấy lại Verified Permissions và CloudFront từ commit gốc.

---

## 2. Chuẩn bị trên máy

Cài các công cụ sau:

| Công cụ | Dùng để | Kiểm tra |
|---|---|---|
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | Build Lambda và chạy app CDK | `dotnet --version` |
| [Node.js LTS](https://nodejs.org/) | Chạy CDK CLI | `node --version` |
| AWS CDK CLI | Deploy | `npm install -g aws-cdk`, rồi `cdk --version` |
| [AWS CLI v2](https://docs.aws.amazon.com/cli/latest/userguide/getting-started-install.html) | Đăng nhập, tạo user Cognito | `aws --version` |
| Amazon.Lambda.Tools | Đóng gói Lambda .NET | `dotnet tool install -g Amazon.Lambda.Tools` |
| Docker Desktop (tuỳ chọn) | Chạy integration test (Testcontainers DynamoDB local). CDK cũng dùng Docker để đóng gói Lambda nếu máy chưa có `Amazon.Lambda.Tools` | `docker version` |

Kiến trúc Lambda (x86_64 hoặc arm64) được chọn **theo CPU của máy chạy lệnh deploy** (xem [LambdaFunction.cs](cdk/src/SharedConstructs/LambdaFunction.cs)). Máy Windows thông thường sẽ ra x86_64.

---

## 3. Tạo quyền truy cập AWS

### Cách A: IAM Identity Center / SSO (khuyến nghị)

```powershell
aws configure sso
# Đặt tên profile, ví dụ: bookstore
aws sso login --profile bookstore
```

### Cách B: IAM user với access key

1. Vào **IAM → Users → Create user**, gắn quyền. README gốc dùng `AdministratorAccess`; chỉ nên làm vậy với tài khoản học tập hoặc sandbox.
2. Tạo **Access key** (loại *Command Line Interface*).
3. Cấu hình trên máy:

```powershell
aws configure --profile bookstore
# AWS Access Key ID:     <key>
# AWS Secret Access Key: <secret>
# Default region name:   ap-southeast-1
# Default output format: json
```

Kiểm tra đã kết nối đúng tài khoản:

```powershell
aws sts get-caller-identity --profile bookstore
```

Đặt profile và region mặc định cho phiên PowerShell hiện tại để khỏi phải gõ lại:

```powershell
$Env:AWS_PROFILE = "bookstore"
$Env:AWS_REGION  = "ap-southeast-1"
```

> **Chọn region:** region phải có **Amazon Rekognition** (dùng để kiểm duyệt ảnh). `us-east-1` và `ap-southeast-1` đều có. Nếu chọn region khác, hãy kiểm tra trước.
>
> **Quyền của user:** user IAM cần quyền rộng (CloudFormation, IAM, Lambda, S3, ECR, SSM, Cognito, API Gateway, DynamoDB, Step Functions, EventBridge, SQS...). Với tài khoản học tập, gắn `AdministratorAccess` (đăng nhập root → IAM → Users → user → Add permissions). Thiếu quyền thì `cdk bootstrap` báo `not authorized to perform: cloudformation:DescribeStacks`.

**Không** commit access key vào repo, và không đưa vào `cdk.json` hay `appsettings`.

---

## 4. Bootstrap CDK (làm một lần cho mỗi tài khoản + region)

```powershell
$ACCOUNT = aws sts get-caller-identity --query Account --output text
cdk bootstrap aws://$ACCOUNT/$Env:AWS_REGION
```

Lệnh này tạo stack `CDKToolkit` (bucket S3 chứa asset và các role deploy). Nếu bỏ bước này, `cdk deploy` sẽ báo lỗi *"This stack uses assets, so the toolkit stack must be deployed"*.

---

## 5. Build và deploy

Chạy tại thư mục gốc của dự án (thư mục chứa `BobsBookStore.sln`):

```powershell
dotnet build BobsBookStore.sln

# 1) Cognito
cdk deploy AuthenticationStack --require-approval=never `
  --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"

# 2) API, DynamoDB, S3, Lambda...
cdk deploy BookInventoryServiceStack --require-approval=never `
  --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

Có thể xem trước thay đổi trước khi deploy:

```powershell
cdk diff BookInventoryServiceStack --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

### Môi trường riêng cho từng người (postfix)

Mỗi thành viên có thể tự tạo một bộ tài nguyên riêng có hậu tố, để không đụng vào môi trường chung:

```powershell
$Env:STACK_POSTFIX = "-ab"
cdk deploy AuthenticationStack$Env:STACK_POSTFIX --require-approval=never --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
cdk deploy BookInventoryServiceStack$Env:STACK_POSTFIX --require-approval=never --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

Với môi trường có postfix, bucket S3 và bảng DynamoDB dùng `RemovalPolicy.DESTROY`. Môi trường không có postfix dùng `RETAIN`, nghĩa là dữ liệu còn lại sau khi xoá stack.

---

## 6. Lấy thông tin kết nối sau khi deploy

```powershell
aws cloudformation describe-stacks --stack-name AuthenticationStack `
  --query "Stacks[0].Outputs" --output table

aws cloudformation describe-stacks --stack-name BookInventoryServiceStack `
  --query "Stacks[0].Outputs" --output table
```

| Output | Dùng cho |
|---|---|
| `UserPoolId` | Tạo user, đăng nhập Cognito |
| `ClientId` | Đăng nhập (`admin-initiate-auth`) và cấu hình frontend |
| `BookInventoryService-APIEndpointOutput` | URL gốc của API (`https://xxxx.execute-api.<region>.amazonaws.com/prod/`) |

Ảnh đã duyệt nằm trong bucket `bookinventory-published-image-<account>-<region>` (bucket private, chưa có CloudFront; xem mục 1).

---

## 7. Kiểm tra kết nối

### 7.1 Tạo user và gán role

```powershell
$POOL = "<UserPoolId>"
aws cognito-idp admin-create-user --user-pool-id $POOL --username john@example.com `
  --user-attributes Name="given_name",Value="john" Name="family_name",Value="smith"
aws cognito-idp admin-set-user-password --user-pool-id $POOL --username john@example.com `
  --password "Passw0rd1" --permanent
aws cognito-idp admin-add-user-to-group --user-pool-id $POOL --username john@example.com --group-name Customer
```

Mật khẩu phải có ít nhất 6 ký tự, gồm chữ thường và số.

### 7.2 Lấy access token

```powershell
aws cognito-idp admin-initiate-auth --user-pool-id $POOL --client-id <ClientId> `
  --auth-flow ADMIN_NO_SRP_AUTH `
  --auth-parameters USERNAME=john@example.com,PASSWORD=Passw0rd1 `
  --query "AuthenticationResult.AccessToken" --output text
```

### 7.3 Gọi API

| Method | Path | Quyền |
|---|---|---|
| GET | `/books?pageSize=2&cursor=null` | Ai cũng gọi được |
| GET | `/books/{id}` | Ai cũng gọi được |
| POST | `/books` | `Customer` |
| PUT | `/books/{id}` | `Customer`, `Admin` |
| GET | `/books/{id}/{fileName}` | `Customer` (trả về presigned URL để upload ảnh) |

Header `Authorization` chứa **access token, không có chữ `Bearer`**. Ví dụ:

```powershell
$API   = "<APIEndpointOutput>"
$TOKEN = "<AccessToken>"
Invoke-RestMethod "$API/books?pageSize=5&cursor=null"
Invoke-RestMethod "$API/books" -Method Post -Headers @{ Authorization = $TOKEN } -ContentType "application/json" -Body '{
  "name":"2020: The Apocalypse","author":"Li Juan","bookType":"Hardcover","condition":"Like New",
  "genre":"Mystery","publisher":"Astral Publishing","year":2024,"isbn":"6556784356",
  "summary":"test","price":5,"quantity":10 }'
```

Upload ảnh `.jpg`/`.png` bằng presigned URL (`PUT`). Step Functions sẽ kiểm duyệt ảnh bằng Rekognition, resize, rồi chuyển sang bucket published.

---

## 8. Chạy local và kết nối tới AWS

- **Unit test** không cần AWS: `dotnet test BobsBookStore.sln --filter "FullyQualifiedName!~IntegrationTests"` (27 test).
- **Integration test** ([BookInventory.Repository.IntegrationTests](tests/BookInventory/BookInventory.Repository.IntegrationTests)) dùng Testcontainers để chạy DynamoDB local trong Docker, không gọi AWS. Cần Docker Desktop đang chạy; không có Docker thì 9 test này báo `Docker is either not running or misconfigured`.
- Nếu đang mở **Lambda Test Tool**, nó khoá các file `.dll` trong `bin/`, làm `dotnet build`/`dotnet test` báo `MSB3027 ... file is locked`. Tắt tool, hoặc chạy test với `--artifacts-path <thư mục khác>`.
- Lambda đọc cấu hình qua biến môi trường do CDK truyền vào (tên bảng, bucket, user pool...). Khi chạy local bằng Lambda Test Tool, cần đặt các biến đó giống như trong **Lambda → Configuration → Environment variables**.

### Kết nối frontend

Frontend cần 3 giá trị: **API URL**, **UserPoolId**, **ClientId** (lấy ở mục 6). Hiện chưa có CloudFront để hiển thị ảnh (xem mục 1). CORS chỉ cho phép một origin, đặt ở `allowedOrigin` trong [cdk.json](cdk.json) (mặc định `http://localhost:3000`, dùng cho [frontend/](frontend/)). Khi frontend có domain thật, đổi giá trị này rồi deploy lại.

---

## 9. Deploy tự động bằng GitHub Actions (OIDC, không dùng access key)

Nếu muốn CI/CD tự deploy, hãy dùng OIDC thay vì lưu access key trong GitHub.

### 9.1 Tạo trên AWS (một lần)

1. **IAM → Identity providers → Add provider**: chọn OpenID Connect, URL `https://token.actions.githubusercontent.com`, audience `sts.amazonaws.com`.
2. Tạo role, ví dụ `Bookstore-GitHub-Actions-Role`, với trust policy chỉ cho phép repo của bạn:

```json
{
  "Version": "2012-10-17",
  "Statement": [{
    "Effect": "Allow",
    "Principal": { "Federated": "arn:aws:iam::<ACCOUNT_ID>:oidc-provider/token.actions.githubusercontent.com" },
    "Action": "sts:AssumeRoleWithWebIdentity",
    "Condition": {
      "StringEquals": { "token.actions.githubusercontent.com:aud": "sts.amazonaws.com" },
      "StringLike":   { "token.actions.githubusercontent.com:sub": "repo:<OWNER>@<OWNER_ID>/<REPO>@<REPO_ID>:environment:Product" }
    }
  }]
}
```

> GitHub hiện ghi `sub` kèm ID cố định của owner và repo, ví dụ `repo:vuminhhoang09032002-ship-it@367655888/bookstore-aws@1492130230:environment:Product`. Dạng cũ `repo:<OWNER>/<REPO>:...` sẽ bị từ chối (`Not authorized to perform sts:AssumeRoleWithWebIdentity`). Giá trị `sub` thật xem trong CloudTrail, sự kiện `AssumeRoleWithWebIdentity`.

3. Quyền của role: chỉ cho phép assume các role do CDK bootstrap tạo ra. Đây là cách tối thiểu và đủ để `cdk deploy`:

```json
{
  "Version": "2012-10-17",
  "Statement": [{
    "Effect": "Allow",
    "Action": "sts:AssumeRole",
    "Resource": "arn:aws:iam::<ACCOUNT_ID>:role/cdk-*"
  }]
}
```

### 9.2 Cấu hình trên GitHub

- **Settings → Environments → `Product`**: thêm *Required reviewers*.
- **Variables** của environment: `AWS_ROLE_ARN`, `AWS_REGION`.

### 9.3 Workflow mẫu `.github/workflows/deploy.yml`

```yaml
name: Deploy
on:
  push:
    branches: [main]
permissions:
  id-token: write
  contents: read
jobs:
  deploy:
    runs-on: ubuntu-latest
    environment: Product
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: 8.0.x }
      - uses: actions/setup-node@v4
        with: { node-version: 20 }
      - run: npm install -g aws-cdk && dotnet tool install -g Amazon.Lambda.Tools
      - uses: aws-actions/configure-aws-credentials@v4
        with:
          role-to-assume: ${{ vars.AWS_ROLE_ARN }}
          aws-region: ${{ vars.AWS_REGION }}
      - run: dotnet test BobsBookStore.sln --filter "FullyQualifiedName!~IntegrationTests"
      - run: cdk deploy AuthenticationStack --require-approval=never --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
      - run: cdk deploy BookInventoryServiceStack --require-approval=never --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

Runner `ubuntu-latest` là x86_64, nên Lambda sẽ được build cho x86_64.

### Các tài nguyên KHÔNG cần cho dự án này

Danh sách hạ tầng kiểu NeonFoodmap (VPC/NAT, security group, RDS MySQL, ECR, ECS Fargate, ALB, `ECS-TaskExecution-Role`...) dành cho ứng dụng chạy container. Dự án này không dùng đến chúng. Chỉ phần **OIDC + role cho GitHub Actions** và **environment có reviewer** là dùng lại được (mục 9.1, 9.2).

---

## 10. Giám sát và chi phí

- **CloudWatch Logs**: mỗi Lambda có log group riêng, hiện chỉ giữ **1 ngày** (`LogRetention = ONE_DAY` trong [LambdaFunction.cs](cdk/src/SharedConstructs/LambdaFunction.cs)). Có thể tăng lên, ví dụ 30 ngày. API Gateway có access log riêng.
- **X-Ray**: đã bật tracing cho cả Lambda và API Gateway.
- **Metrics**: namespace tuỳ chỉnh `BookInventory` (Lambda Powertools).
- **DLQ**: mỗi Lambda có một SQS queue `...FunctionDLQ`. Nên tạo alarm khi queue có message.
- **Budget**: tạo trong **Billing → Budgets** (ví dụ 5–10 USD/tháng) để được cảnh báo. Dùng ít thì chi phí gần như nằm trong Free Tier; tốn tiền nhất là Rekognition khi upload nhiều ảnh. Tài khoản Free plan xem credit còn lại bằng `aws freetier get-account-plan-state --region us-east-1`.

---

## 11. Xoá tài nguyên

Xoá theo thứ tự ngược lại:

```powershell
cdk destroy BookInventoryServiceStack --force --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
cdk destroy AuthenticationStack --force --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
```

Ở môi trường không có postfix, bucket S3 và bảng DynamoDB được **giữ lại**. Hãy xoá tay trong console (làm rỗng bucket trước, kể cả các phiên bản cũ, vì bucket có bật versioning).

---

## 12. Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| `Unable to resolve AWS account` | Chưa đăng nhập: chạy `aws sso login` hoặc kiểm tra `$Env:AWS_PROFILE` |
| `toolkit stack must be deployed` | Chạy `cdk bootstrap` (mục 4) |
| `Parameter /bookstore/authentication/... not found` | Chưa deploy `AuthenticationStack`, hoặc `STACK_POSTFIX` giữa hai stack không giống nhau |
| Lỗi đóng gói Lambda / Docker | Cài `Amazon.Lambda.Tools` hoặc mở Docker Desktop |
| `Bucket already exists` | Tên bucket có kèm account và region; nếu deploy lại sau khi xoá stack mà bucket bị giữ lại (RETAIN), hãy xoá bucket cũ hoặc dùng postfix |
| API trả về `401`/`403` | Token hết hạn (1 giờ), hoặc user chưa thuộc group đúng role (`POST /books` cần `Customer`) |
| `not authorized to perform: cloudformation:DescribeStacks` khi bootstrap | User IAM thiếu quyền: gắn `AdministratorAccess` (mục 3) |
| `The AWS Access Key Id needs a subscription for the service (VerifiedPermissions)` | Tài khoản đang ở Free plan. Code hiện tại đã bỏ Verified Permissions (mục 1) |
| `Your account must be verified before you can add new CloudFront resources` | Tài khoản mới chưa được xác minh. Code hiện tại đã bỏ CloudFront; muốn dùng thì mở case **Account and billing** với AWS Support |
| `'MemorySize' value failed to satisfy constraint: ... less than or equal to 512` | Hạn mức tài khoản mới. Code hiện tại mặc định 512 MB |
| `Bucket name should be between 3 and 63 characters long` | Tên bucket quá dài với region dài. Code hiện tại đã rút gọn tiền tố |
| Stack ở trạng thái `ROLLBACK_COMPLETE` | Lần tạo đầu bị lỗi. Phải xoá stack (`aws cloudformation delete-stack --stack-name <tên>`), và xoá bảng/bucket bị giữ lại (RETAIN), rồi mới deploy lại |
| `Other CLIs (PID=...) are currently reading from cdk.out` | Lần chạy CDK trước bị ngắt để lại file khoá. Nếu PID đó không còn là tiến trình CDK, xoá `cdk.out/read.<PID>.*.lock` |
| `GET /books` trả về `502 Internal server error` | Đã sửa: X-Ray không nhận annotation `null` khi không có `cursor` |
