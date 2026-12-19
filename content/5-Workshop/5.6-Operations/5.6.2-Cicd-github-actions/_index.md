---
title : "CI/CD với GitHub Actions"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.6.2. </b> "
---

{{% notice info %}}
Phần này là **phần mở rộng**: repo gốc deploy bằng lệnh `cdk deploy` trên máy. Pipeline dưới đây tự động hoá đúng các lệnh đó, dùng **OIDC** để GitHub Actions nhận quyền tạm thời thay vì lưu access key.
{{% /notice %}}

### 5.6.2.1 Tạo OIDC provider và IAM role (làm một lần)

1. Mở **IAM → Identity providers → Add provider**, chọn **OpenID Connect**:
   - Provider URL: `https://token.actions.githubusercontent.com`
   - Audience: `sts.amazonaws.com`
2. Tạo role `Bookstore-GitHub-Actions-Role` với **trust policy** chỉ cho phép repo của bạn, ở environment `production`:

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

3. Gắn **permission policy** tối thiểu: chỉ cho phép assume các role do `cdk bootstrap` tạo ra. Các role này đã có đủ quyền để deploy stack.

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

<!-- Ảnh minh hoạ: IAM Identity provider token.actions.githubusercontent.com -->

### 5.6.2.2 Cấu hình GitHub

| Mục | Giá trị |
|---|---|
| **Settings → Environments → New environment** | Tên `production`, bật *Required reviewers* (1–2 người duyệt) |
| Environment variable `AWS_ROLE_ARN` | ARN của `Bookstore-GitHub-Actions-Role` |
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

### 5.6.2.4 Luồng pipeline

Developer → `git push main` → **GitHub Actions** → chờ reviewer duyệt environment `production` → **OIDC** lấy credential tạm thời → `dotnet test` (unit test) → `cdk deploy` 2 stack → **CloudFormation** cập nhật tài nguyên.

| Bước | Ý nghĩa |
|---|---|
| `permissions: id-token: write` | Cho phép job xin OIDC token từ GitHub |
| `environment: production` | Bắt buộc người duyệt trước khi deploy, và khớp điều kiện `sub` trong trust policy |
| `dotnet test ... !~IntegrationTests` | Chỉ chạy unit test, bỏ integration test cần DynamoDB thật |
| `cdk deploy` | Runner `ubuntu-latest` là x86_64 nên Lambda được build cho x86_64 |

<!-- Ảnh minh hoạ: GitHub Actions run thành công -->
