---
title : "Isolated Environment with a Postfix"
date : 2026-12-16
weight : 4
chapter : false
pre : " <b> 5.4.4. </b> "
---

### 5.4.4.1 Idea

When several developers work on the project, each can create an **isolated set of resources** for testing without affecting the shared environment. The project supports this with the `STACK_POSTFIX` environment variable: every stack, table, bucket, Lambda and SSM parameter name gets the suffix.

Keep the suffix short (2–3 characters), for example `-ab`.

### 5.4.4.2 Deploy a postfix environment

```powershell
$Env:STACK_POSTFIX = "-ab"
cdk deploy AuthenticationStack$Env:STACK_POSTFIX --require-approval=never `
  --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
cdk deploy BookInventoryServiceStack$Env:STACK_POSTFIX --require-approval=never `
  --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

Result: stacks `AuthenticationStack-ab`, `BookInventoryServiceStack-ab`, table `BookInventory-ab`, parameter `/bookstore/authentication/user-pool-id-ab`...

### 5.4.4.3 RemovalPolicy differences

| Environment | S3 buckets, DynamoDB table, state machine | Meaning |
|---|---|---|
| No postfix (shared) | `RemovalPolicy.RETAIN` | Data survives stack deletion, protecting real data |
| With postfix (personal) | `RemovalPolicy.DESTROY` | Deleting the stack removes everything; good for temporary environments |

{{% notice tip %}}
After testing and merging a feature, `cdk destroy` both postfix stacks to avoid charges.
{{% /notice %}}
