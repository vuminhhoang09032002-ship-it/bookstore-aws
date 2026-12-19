---
title : "Introduction"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.1. </b> "
---

## The challenge: modernizing a .NET monolith into a serverless architecture on AWS

*Bob's Used Books* started as an ASP.NET monolith: every feature (inventory, orders, users...) lived in one application running on servers with a relational database. That model is hard to scale per feature, costs money even with no traffic, and every small change requires redeploying the whole system.

The **Bob's Used Bookstore Serverless** project addresses this by:

- **Extracting microservices**: the first step extracts the **BookInventory** domain into an independent service.
- **Going fully serverless**: no servers, no VPC/EC2 to manage; pay per request.
- **Infrastructure as Code**: every resource is defined with **AWS CDK (C#)**, the same language as the application.
- **Role-based security**: authentication with **Amazon Cognito**, authorization decoupled from code with **Amazon Verified Permissions** (Cedar policy language).
- **Event-driven async processing**: book cover images are moderated by **Amazon Rekognition** and resized automatically via **EventBridge + Step Functions**.

## System Architecture

### Overall Architecture

![Overall architecture](/images/5-Workshop/architecture.png?featherlight=false&width=90pc)

#### Authentication Layer
- **Amazon Cognito User Pool** `book-store-users`: email sign-in, password at least 6 characters with lowercase letters and digits.
- **App client** `api-login`: supports `ADMIN_NO_SRP_AUTH`, `USER_SRP_AUTH` and OAuth (authorization code, implicit). Tokens are valid for 1 hour.
- 2 user groups: **Admin** and **Customer**.
- User pool details are written to **SSM Parameter Store** (`/bookstore/authentication/user-pool-id`, `/bookstore/authentication/user-pool-client-id`) so the second stack can read them.

#### API and Authorization Layer
- **Amazon API Gateway** (REST API, Regional endpoint, stage `prod`) with CORS, JSON access logs and X-Ray tracing.
- A **Lambda Authorizer** reads the access token from the `Authorization` header, extracts the username from the JWT, then calls **Amazon Verified Permissions** (`IsAuthorizedWithToken`) to decide Allow/Deny.
- **Amazon Verified Permissions** holds a policy store (schema `BookInventoryApi`) and one Cedar policy per role. The Cognito user pool is the *identity source*; Cognito groups map to `UserGroup`.

#### Compute Layer (Lambda .NET 8)
Each endpoint is its own Lambda function written with the **Lambda Annotations Framework** and **AWS Lambda Powertools** (Logging, Metrics, Tracing), 1024 MB memory, each with its own **SQS dead-letter queue**.

| Endpoint | Lambda | Access |
|---|---|---|
| `GET /books` | `ListBook` | Public |
| `GET /books/{id}` | `SearchBook` | Public |
| `POST /books` | `AddBook` | `Customer` |
| `PUT /books/{id}` | `UpdateBook` | `Customer`, `Admin` |
| `GET /books/{id}/{fileName}` | `GetCoverPageUploadApi` (presigned URL) | `Customer` |

#### Data Layer
- **Amazon DynamoDB** table `BookInventory`, partition key `BookId`, **PAY_PER_REQUEST** billing.
- **GSI1**: `GSI1PK` is the last-updated month (`yyyyMM`), `GSI1SK` is `BookId`, used to list books by update time with cursor-based pagination.

#### Image Storage and Processing Layer
- **Raw image S3 bucket** `bookinventoryservice-coverpage-images-<account>-<region>` (versioned, sends events to EventBridge).
- **Published image S3 bucket** `bookinventoryservice-published-image-<account>-<region>` (all public access blocked).
- **Amazon CloudFront** reads the published bucket through an **Origin Access Identity (OAI)**.
- **EventBridge rule** `BookInventoryImageUpload-Rule` only matches `Object Created` events for `.png/.PNG/.jpg/.JPG`.
- **Step Functions** `BookInventory-ImageValidation` orchestrates: size check → Rekognition moderation → resize to 400x600 → write to the published bucket → delete the original.

## Main Flows

### User Request Flow

Client → **Cognito** (access token) → **API Gateway** → **Lambda Authorizer** → **Verified Permissions** (Allow/Deny) → business **Lambda** → **DynamoDB**

1. The user signs in to Cognito and receives an access token (JWT).
2. The client calls the API with the token in the `Authorization` header (no `Bearer` prefix).
3. For protected endpoints, API Gateway invokes the Lambda Authorizer, which asks Verified Permissions whether the user's group may perform the action `"<method> <path>"`.
4. If allowed, the business Lambda reads/writes DynamoDB and returns JSON.

### Cover Image Upload and Moderation Flow

Client → `GET /books/{id}/{fileName}` → **Presigned URL** (expires in 5 minutes) → **PUT image to S3** → **EventBridge** → **Step Functions** → **Rekognition** → **resize Lambda** → **published S3** → **CloudFront**

1. A Customer requests a presigned URL for a book; the image is stored under the `{bookId}/` prefix.
2. The client uploads the image directly to S3 with the presigned URL (no Lambda in the data path).
3. S3 emits an `Object Created` event to EventBridge; the rule starts the state machine.
4. The `ValidateImage` Lambda calls `DetectModerationLabels`. If the image has a banned label (Explicit Nudity, Violence, Drugs, Hate Symbols...), the workflow ends in **Fail** and the image is kept for manual review.
5. If the image is safe, the `ResizeImage` Lambda (Magick.NET) resizes it to 400x600 and writes it to the published bucket with the correct `Content-Type`.
6. Step Functions calls the S3 `deleteObject` API directly to remove the original, then ends in **Succeed**. The image is served through CloudFront.

### Observability

- **CloudWatch Logs**: structured JSON logs from Powertools for every Lambda, plus API Gateway access logs.
- **CloudWatch Metrics**: custom metrics (for example cold starts) per service namespace.
- **AWS X-Ray**: end-to-end tracing API Gateway → Lambda → DynamoDB/S3/Verified Permissions, and the state machine.
- **SQS DLQ**: each Lambda has a queue that receives failed asynchronous invocations.

## AWS Components Used

| Service | Purpose |
|---|---|
| AWS CDK / AWS CloudFormation | Define and deploy infrastructure in C# |
| Amazon Cognito | User pool, Admin/Customer groups, JWT issuing |
| Amazon Verified Permissions | Cedar policy-based authorization, decoupled from code |
| Amazon API Gateway | REST API, CORS, access logs, tracing |
| AWS Lambda (.NET 8) | API handlers, authorizer, image moderation and resize |
| Amazon DynamoDB | Book data, GSI for pagination |
| Amazon S3 | Raw and published cover images |
| Amazon CloudFront | CDN for published images |
| Amazon EventBridge | Receives image upload events from S3 |
| AWS Step Functions | Orchestrates the image moderation workflow |
| Amazon Rekognition | Detects inappropriate content in images |
| AWS Systems Manager Parameter Store | Shares Cognito details between the 2 stacks |
| Amazon SQS | Dead-letter queue per Lambda |
| Amazon CloudWatch | Logs, metrics |
| AWS X-Ray | Distributed tracing |
| AWS IAM | Least-privilege roles per Lambda (CDK `Grant*`) |
