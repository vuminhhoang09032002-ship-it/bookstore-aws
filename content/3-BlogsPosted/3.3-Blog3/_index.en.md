---
title : "Blog 3"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 3.3. </b> "
---

## Infrastructure as code with AWS CDK for .NET developers

**Post link:** *(add the link to the AWS Study Group post)*

### Why CDK?

With more than 10 AWS services, clicking through the console is slow, error-prone and not repeatable. **AWS CDK** lets us write infrastructure in **C#**, the same language as the application, with IntelliSense and compile-time type checks. CDK generates the CloudFormation template and deploys it for us.

### Splitting stacks

The project has 2 stacks:

- `AuthenticationStack`: Cognito user pool, app client, Admin/Customer groups. Writes the user pool and client IDs to **SSM Parameter Store**.
- `BookInventoryServiceStack`: API Gateway, Lambda, DynamoDB, S3, CloudFront, Step Functions, EventBridge, Verified Permissions. Reads the Cognito details from SSM.

This keeps the rarely-changing authentication stack stable while the service stack can be redeployed often.

### Per-member environments

Setting the `STACK_POSTFIX` environment variable (for example `-phuc`) adds a suffix to stack and resource names, so all 3 members can deploy side by side in one account. Suffixed environments use `RemovalPolicy.DESTROY` and can be wiped; the main environment uses `RETAIN` so data is not lost.

### Common commands

```
cdk bootstrap            # prepare the account/region the first time
cdk synth                # generate the CloudFormation template
cdk diff                 # review changes before deploying
cdk deploy <Stack>       # deploy
cdk destroy <Stack>      # delete
```

### Lessons learned

- Always run `cdk diff` before deploying to avoid unintended resource replacement.
- `RETAIN` resources (S3 buckets, DynamoDB table) survive `cdk destroy` and must be deleted manually.
- Tag the whole app with `Project` to filter costs in Cost Explorer.
