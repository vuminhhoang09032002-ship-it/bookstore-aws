---
title : "CI/CD with GitHub Actions"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.6.2. </b> "
---

{{% notice info %}}
This section is an **extension**: the original repository deploys with `cdk deploy` from a workstation. The pipeline below automates the same commands and uses **OIDC** so GitHub Actions gets temporary credentials instead of stored access keys.
{{% /notice %}}

### 5.6.2.1 Create the OIDC provider and IAM role (once)

1. Open **IAM → Identity providers → Add provider**, choose **OpenID Connect**:
   - Provider URL: `https://token.actions.githubusercontent.com`
   - Audience: `sts.amazonaws.com`
2. Create the role `Bookstore-GitHub-Actions-Role` with a **trust policy** that only allows your repository in the `production` environment:

   ```json
   {
     "Version": "2012-10-17",
     "Statement": [{
       "Effect": "Allow",
       "Principal": { "Federated": "arn:aws:iam::<ACCOUNT_ID>:oidc-provider/token.actions.githubusercontent.com" },
       "Action": "sts:AssumeRoleWithWebIdentity",
       "Condition": {
         "StringEquals": { "token.actions.githubusercontent.com:aud": "sts.amazonaws.com" },
         "StringLike":   { "token.actions.githubusercontent.com:sub": "repo:<OWNER>/<REPO>:environment:production" }
       }
     }]
   }
   ```

3. Attach a minimal **permission policy**: only allow assuming the roles created by `cdk bootstrap`, which already hold the deploy permissions.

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

### 5.6.2.2 GitHub configuration

| Item | Value |
|---|---|
| **Settings → Environments → New environment** | Name `production`, enable *Required reviewers* (1–2) |
| Environment variable `AWS_ROLE_ARN` | ARN of `Bookstore-GitHub-Actions-Role` |
| Environment variable `AWS_REGION` | `ap-southeast-1` |

### 5.6.2.3 Workflow `.github/workflows/deploy.yml`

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
    environment: production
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

### 5.6.2.4 Pipeline flow

Developer → `git push main` → **GitHub Actions** → reviewer approves the `production` environment → **OIDC** temporary credentials → `dotnet test` (unit tests) → `cdk deploy` both stacks → **CloudFormation** updates resources.

| Step | Meaning |
|---|---|
| `permissions: id-token: write` | Lets the job request an OIDC token from GitHub |
| `environment: production` | Requires approval before deploying, and matches the `sub` condition in the trust policy |
| `dotnet test ... !~IntegrationTests` | Runs unit tests only, skipping integration tests that need real DynamoDB |
| `cdk deploy` | The `ubuntu-latest` runner is x86_64, so Lambdas are built for x86_64 |
