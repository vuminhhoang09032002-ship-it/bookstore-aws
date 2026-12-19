---
title : "Các bước chuẩn bị"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.2. </b> "
---

### 5.2.1 Cài đặt công cụ trên máy

| Công cụ | Dùng để | Lệnh kiểm tra |
|---|---|---|
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | Build Lambda và chạy ứng dụng CDK (C#) | `dotnet --version` |
| [Node.js LTS](https://nodejs.org/) | Chạy AWS CDK CLI | `node --version` |
| AWS CDK CLI | Synth / deploy / destroy stack | `npm install -g aws-cdk` rồi `cdk --version` |
| [AWS CLI v2](https://docs.aws.amazon.com/cli/latest/userguide/getting-started-install.html) | Đăng nhập AWS, tạo user Cognito | `aws --version` |
| Amazon.Lambda.Tools | Đóng gói Lambda .NET | `dotnet tool install -g Amazon.Lambda.Tools` |
| Docker Desktop (khuyến nghị) | CDK dùng để đóng gói Lambda khi không đóng gói được trực tiếp | `docker version` |
| IDE | Visual Studio 2022 / VS Code / JetBrains Rider | |

{{% notice info %}}
Kiến trúc của Lambda (x86_64 hoặc arm64) được chọn **theo CPU của máy chạy lệnh deploy** (xem `cdk/src/SharedConstructs/LambdaFunction.cs`). Máy Windows/Intel thông thường sẽ tạo Lambda x86_64.
{{% /notice %}}

### 5.2.2 Quyền IAM

Workshop cần một IAM user hoặc role có quyền tạo các tài nguyên: CloudFormation, IAM role, Lambda, API Gateway, DynamoDB, S3, CloudFront, Cognito, Verified Permissions, Step Functions, EventBridge, SQS, SSM, CloudWatch Logs.

Với tài khoản học tập (sandbox), có thể dùng IAM user gắn policy **AdministratorAccess** như README gốc. Với môi trường thật, nên giới hạn quyền tối thiểu: sau khi `cdk bootstrap`, user deploy chỉ cần quyền `sts:AssumeRole` lên các role `cdk-*` do CDK tạo ra.

{{% notice warning %}}
Không dùng **root user** để deploy, và không commit access key vào repo (`cdk.json`, `appsettings`...).
{{% /notice %}}

### 5.2.3 Cấu hình AWS CLI

**Cách A – IAM Identity Center / SSO (khuyến nghị):**

```powershell
aws configure sso
# Đặt tên profile, ví dụ: bookstore
aws sso login --profile bookstore
```

**Cách B – IAM user với access key:**

```powershell
aws configure --profile bookstore
# AWS Access Key ID:     <key>
# AWS Secret Access Key: <secret>
# Default region name:   ap-southeast-1
# Default output format: json
```

Kiểm tra kết nối và đặt profile mặc định cho phiên PowerShell:

```powershell
aws sts get-caller-identity --profile bookstore
$Env:AWS_PROFILE = "bookstore"
$Env:AWS_REGION  = "ap-southeast-1"
```

<!-- Ảnh minh hoạ: kết quả lệnh aws sts get-caller-identity (che Account ID) -->

### 5.2.4 Chọn Region

Region phải hỗ trợ cả **Amazon Verified Permissions** và **Amazon Rekognition**. Workshop sử dụng **ap-southeast-1 (Singapore)**; `us-east-1` cũng dùng được.

### 5.2.5 Bootstrap AWS CDK

Bootstrap chỉ cần làm **một lần cho mỗi cặp tài khoản + region**. Lệnh tạo stack `CDKToolkit` gồm bucket S3 chứa asset (mã Lambda đã đóng gói) và các IAM role dùng khi deploy.

```powershell
$ACCOUNT = aws sts get-caller-identity --query Account --output text
cdk bootstrap aws://$ACCOUNT/$Env:AWS_REGION
```

Kết quả mong đợi: stack **CDKToolkit** ở trạng thái `CREATE_COMPLETE` trong CloudFormation.

<!-- Ảnh minh hoạ: CloudFormation console, stack CDKToolkit CREATE_COMPLETE -->

{{% notice note %}}
Nếu bỏ qua bước này, `cdk deploy` sẽ báo lỗi *"This stack uses assets, so the toolkit stack must be deployed"*.
{{% /notice %}}
