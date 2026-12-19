---
title : "Proposal"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 2. </b> "
---

## Bob's Used Bookstore Serverless
#### Modernising the book inventory service with a serverless architecture on AWS

### 1. Executive summary

*Bob's Used Books* is an online used-book store written in .NET as a **monolith**: every feature (inventory, orders, customers, administration) lives in one application and one database. Team **Topup Greenwich** proposes extracting **book inventory management (BookInventory)** into a **serverless microservice** on AWS, written in **.NET 8** and deployed entirely with **AWS CDK (C#)**. The new service scales with traffic, is billed only per request, has fine-grained authorisation and automatically moderates cover images uploaded by users.

### 2. Problem statement

*Current situation*
- The whole application must run all the time, even with few users, so it has a fixed cost.
- A small change to one feature requires rebuilding and redeploying the whole application.
- Authorisation is hard-coded, so it is hard to change and to audit.
- Cover images uploaded by sellers are not moderated and may be inappropriate; images of arbitrary size slow pages down.

*Solution*
- Move BookInventory to **API Gateway + AWS Lambda (.NET 8)**, storing data in **Amazon DynamoDB** on-demand.
- Authenticate with **Amazon Cognito** (Admin and Customer groups) and authorise with **Amazon Verified Permissions** using **Cedar** policies, kept separate from business code.
- Cover images are uploaded straight to **Amazon S3** with a presigned URL. **Amazon EventBridge** starts **AWS Step Functions**, which moderates the image with **Amazon Rekognition**, resizes it to 400x600 and serves it through **Amazon CloudFront**.
- All infrastructure is code (CDK): created and removed with one command, with extra environments per team member.

*Benefits*
- Almost zero cost without traffic; about **2 USD/month** at test traffic (section 6).
- Independent, fast and repeatable deployments.
- Clear authorisation; policies change without code changes.
- Safe cover images of a consistent size, delivered quickly via a CDN.

### 3. Solution architecture

![Overall architecture](/images/5-Workshop/architecture.png?featherlight=false&width=90pc)

*AWS services used*

| Service | Role |
|---|---|
| Amazon API Gateway (REST) | Entry point for the 5 APIs, `prod` stage |
| AWS Lambda (.NET 8) | 5 API functions, 1 Lambda authorizer, 2 image functions |
| Amazon DynamoDB | `BookInventory` table (on-demand) with a month-based GSI for paging |
| Amazon Cognito | User pool, Admin/Customer groups, issues JWTs |
| Amazon Verified Permissions | Stores and evaluates Cedar policies per role |
| Amazon S3 | Original-image bucket and published-image bucket |
| Amazon EventBridge | Captures new-image events from S3 |
| AWS Step Functions | Orchestrates moderation, resizing and deleting the original |
| Amazon Rekognition | Detects inappropriate content in images |
| Amazon CloudFront | Serves approved images while buckets stay private |
| Amazon SQS | Dead-letter queue for each Lambda |
| Amazon CloudWatch, AWS X-Ray | Logs, metrics, alarms, request tracing |
| AWS Systems Manager Parameter Store | Shares Cognito details between the 2 stacks |

*APIs*

| Method | Path | Access |
|---|---|---|
| GET | `/books` | Public |
| GET | `/books/{id}` | Public |
| POST | `/books` | Customer |
| PUT | `/books/{id}` | Customer, Admin |
| GET | `/books/{id}/{fileName}` | Customer (gets a presigned upload URL) |

### 4. Technical implementation

*Phases*
1. **Learn and design** (weeks 1–5): AWS fundamentals and serverless services, analyse the monolith, draw the architecture, estimate cost.
2. **Build** (weeks 6–8): AWS CDK, authorisation, image pipeline, API code and unit tests.
3. **Deploy and test** (week 9): deploy both stacks, functional and authorisation tests, CI/CD with GitHub Actions.
4. **Operate and close** (week 10): monitoring, cost tracking, clean-up, report writing.

*Technical requirements*
- .NET 8 SDK, AWS CLI v2, AWS CDK v2, Node.js, Git.
- An AWS account allowed to create the services above; region `ap-southeast-1`.
- Infrastructure split into 2 stacks: `AuthenticationStack` (Cognito, SSM) and `BookInventoryServiceStack` (everything else).

### 5. Timeline and milestones

| Milestone | Dates | Outcome |
|---|---|---|
| AWS fundamentals | 12/10 – 30/10/2026 | Secure account; IAM, VPC, EC2, S3, Lambda, API Gateway |
| Analysis and proposal | 02/11 – 13/11/2026 | DynamoDB data model, proposal, architecture diagram |
| Build | 16/11 – 04/12/2026 | CDK code, 5 APIs, image pipeline, passing unit tests |
| Deploy and test | 07/12 – 11/12/2026 | System running on AWS, CI/CD |
| Close | 14/12 – 20/12/2026 | Final report, resources deleted |

### 6. Budget estimate

Assumed monthly test traffic: about **100,000 API requests** and **1,000 uploaded images**, region `ap-southeast-1`.

| Service | Estimate (USD/month) |
|---|---|
| API Gateway (REST) | ~0.40 |
| Lambda | ~0.00 (within Free Tier) |
| DynamoDB on-demand | ~0.05 |
| Rekognition (1,000 images) | ~1.00 |
| Step Functions | ~0.10 |
| S3 | ~0.10 |
| CloudFront | ~0.00 (within Free Tier) |
| Cognito | ~0.00 |
| Verified Permissions | ~0.10 |
| CloudWatch, X-Ray, SQS | ~0.20 |
| **Total** | **~2 USD/month** |

{{% notice note %}}
This is the team's rough estimate. Real prices depend on the region and the account's Free Tier plan; check with the [AWS Pricing Calculator](https://calculator.aws/).
{{% /notice %}}

### 7. Risk assessment

| Risk | Impact | Likelihood | Mitigation |
|---|---|---|---|
| Unexpected cost | Medium | Low | AWS Budgets alerts at 50/80/100%; delete resources after testing |
| Leaked access key | High | Low | Never commit keys; least-privilege IAM user; MFA |
| Wrong authorisation config | High | Medium | Separate Cedar policies; 401/403 tests per role |
| Malicious or oversized images | Medium | Medium | Rekognition moderation, resizing, presigned URLs expire after 5 minutes |
| Limited .NET/CDK experience | Medium | Medium | Weekly learning plan, split work per member, peer review |

### 8. Expected outcomes

- A serverless microservice running on AWS, deployed and removed with CDK.
- 5 APIs with authentication and role-based authorisation; an automatically moderated cover image pipeline.
- A unit test suite and a sample CI/CD workflow.
- A bilingual workshop guide that others can follow (see [section 5](../5-workshop/)).
