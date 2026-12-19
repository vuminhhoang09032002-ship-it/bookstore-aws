---
title : "Cost Monitoring"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.6.3. </b> "
---

### 5.6.3.1 Cost per service

Serverless is billed **per use**, so with no traffic it costs almost nothing. At workshop test volumes, most usage fits in the **AWS Free Tier**:

| Service | Billing | Notes |
|---|---|---|
| Lambda | Requests + GB-seconds | Free Tier 1 million requests/month |
| API Gateway (REST) | Requests | Free Tier 1 million requests/month for the first 12 months |
| DynamoDB on-demand | Read/write requests + storage | No charge without requests |
| S3 | Storage + requests | Versioned buckets also store old versions |
| CloudFront | Data transfer + requests | Free Tier 1 TB/month |
| Rekognition | Images analyzed | The main cost driver with many uploads |
| Step Functions (Standard) | State transitions | About 5–7 transitions per image |
| Cognito | MAUs | Free Tier for user pool users |
| Verified Permissions | Authorization requests | One call per protected request |
| CloudWatch / X-Ray | Log volume, traces | Logs kept 1 day, so very small |

{{% notice note %}}
Free Tier depends on the account type (accounts created from 15 July 2025 use the credit-based Free Tier). Check [AWS Free Tier](https://aws.amazon.com/free/) and the [AWS Pricing Calculator](https://calculator.aws/) for your account.
{{% /notice %}}

### 5.6.3.2 Create an AWS Budget

1. Open **Billing and Cost Management → Budgets → Create budget**.
2. Choose **Customize (advanced)** → **Cost budget**.
3. Name it `Bookstore-Monthly-Budget`, period **Monthly**, amount **10 USD**.
4. Add alerts:
   - **Actual** cost above **50%** (5 USD).
   - **Actual** cost above **80%** (8 USD).
   - **Forecasted** cost above **100%** (10 USD).
5. Enter the alert email and choose **Create budget**.

{{% notice tip %}}
Tag every resource (for example `Project=Bookstore`) with `Tags.Of(app).Add("Project", "Bookstore")` in the CDK `Program.cs`, then filter Budgets and Cost Explorer by that tag.
{{% /notice %}}
