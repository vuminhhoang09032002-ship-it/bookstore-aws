---
title : "Prerequisites"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.2. </b> "
---

### 5.2.1 Install local tools

| Tool | Used for | Check |
|---|---|---|
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | Build the Lambdas and run the CDK app (C#) | `dotnet --version` |
| [Node.js LTS](https://nodejs.org/) | Run the AWS CDK CLI | `node --version` |
| AWS CDK CLI | Synth / deploy / destroy stacks | `npm install -g aws-cdk` then `cdk --version` |
| [AWS CLI v2](https://docs.aws.amazon.com/cli/latest/userguide/getting-started-install.html) | Sign in to AWS, create Cognito users | `aws --version` |
| Amazon.Lambda.Tools | Package .NET Lambdas | `dotnet tool install -g Amazon.Lambda.Tools` |
| Docker Desktop (recommended) | Used by CDK to bundle Lambdas when local bundling fails | `docker version` |
| IDE | Visual Studio 2022 / VS Code / JetBrains Rider | |

{{% notice info %}}
The Lambda architecture (x86_64 or arm64) is chosen **from the CPU of the machine running the deploy** (see `cdk/src/SharedConstructs/LambdaFunction.cs`). A typical Windows/Intel machine produces x86_64 Lambdas.
{{% /notice %}}

### 5.2.2 IAM permissions

You need an IAM user or role allowed to create: CloudFormation, IAM roles, Lambda, API Gateway, DynamoDB, S3, CloudFront, Cognito, Verified Permissions, Step Functions, EventBridge, SQS, SSM and CloudWatch Logs resources.

For a learning (sandbox) account, an IAM user with **AdministratorAccess** works, as in the original README. For real environments, use least privilege: after `cdk bootstrap`, the deploying principal only needs `sts:AssumeRole` on the `cdk-*` roles that CDK created.

{{% notice warning %}}
Do not deploy with the **root user**, and never commit access keys to the repository (`cdk.json`, `appsettings`...).
{{% /notice %}}

### 5.2.3 Configure the AWS CLI

**Option A – IAM Identity Center / SSO (recommended):**

```powershell
aws configure sso
# Profile name, for example: bookstore
aws sso login --profile bookstore
```

**Option B – IAM user with access keys:**

```powershell
aws configure --profile bookstore
# AWS Access Key ID:     <key>
# AWS Secret Access Key: <secret>
# Default region name:   ap-southeast-1
# Default output format: json
```

Verify the connection and set defaults for the PowerShell session:

```powershell
aws sts get-caller-identity --profile bookstore
$Env:AWS_PROFILE = "bookstore"
$Env:AWS_REGION  = "ap-southeast-1"
```

### 5.2.4 Choose a Region

The Region must support both **Amazon Verified Permissions** and **Amazon Rekognition**. This workshop uses **ap-southeast-1 (Singapore)**; `us-east-1` also works.

### 5.2.5 Bootstrap AWS CDK

Bootstrap once **per account + Region**. It creates the `CDKToolkit` stack with an S3 bucket for assets (packaged Lambda code) and the IAM roles used during deployment.

```powershell
$ACCOUNT = aws sts get-caller-identity --query Account --output text
cdk bootstrap aws://$ACCOUNT/$Env:AWS_REGION
```

Expected result: the **CDKToolkit** stack is `CREATE_COMPLETE` in CloudFormation.

{{% notice note %}}
If you skip this step, `cdk deploy` fails with *"This stack uses assets, so the toolkit stack must be deployed"*.
{{% /notice %}}
