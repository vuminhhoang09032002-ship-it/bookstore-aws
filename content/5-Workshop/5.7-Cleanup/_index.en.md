---
title : "Clean Up Resources"
date : 2026-12-16
weight : 7
chapter : false
pre : " <b> 5.7. </b> "
---

When you finish the workshop, delete the resources to avoid charges. Delete them **in the reverse order** of deployment.

### 5.7.1 Delete BookInventoryServiceStack

```powershell
cdk destroy BookInventoryServiceStack --force `
  --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

### 5.7.2 Delete AuthenticationStack

```powershell
cdk destroy AuthenticationStack --force `
  --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
```

You can also delete both stacks in the **CloudFormation console** (select stack → **Delete**), `BookInventoryServiceStack` first.

### 5.7.3 Delete retained resources (RETAIN)

Without a postfix, these resources are **not** deleted with the stack:

| Resource | How to delete |
|---|---|
| S3 `bookinventoryservice-coverpage-images-<account>-<region>` | **Empty** the bucket (including all old versions, since it is versioned), then **Delete** |
| S3 `bookinventoryservice-published-image-<account>-<region>` | Same as above |
| DynamoDB `BookInventory` | **DynamoDB → Tables → Delete table** |
| Step Functions `BookInventory-ImageValidation` | **Step Functions → State machines → Delete** |
| API Gateway and Lambda log groups (if any remain) | **CloudWatch → Log groups → Delete** |

With the CLI:

```powershell
$ACCOUNT = aws sts get-caller-identity --query Account --output text
$REGION  = $Env:AWS_REGION
foreach ($b in "bookinventoryservice-coverpage-images-$ACCOUNT-$REGION", "bookinventoryservice-published-image-$ACCOUNT-$REGION") {
  # Delete every version and delete marker, then the bucket
  aws s3api list-object-versions --bucket $b --output json --query '{Objects: Versions[].{Key:Key,VersionId:VersionId}}' | Out-File -Encoding ascii versions.json
  aws s3api delete-objects --bucket $b --delete file://versions.json
  aws s3api list-object-versions --bucket $b --output json --query '{Objects: DeleteMarkers[].{Key:Key,VersionId:VersionId}}' | Out-File -Encoding ascii markers.json
  aws s3api delete-objects --bucket $b --delete file://markers.json
  aws s3 rb "s3://$b"
}
aws dynamodb delete-table --table-name BookInventory
```

{{% notice warning %}}
This **permanently** deletes book data and cover images. Run it only when you no longer need the data. If a bucket is already empty, `delete-objects` reports an error you can ignore.
{{% /notice %}}

### 5.7.4 Other resources

- Postfix environments: `cdk destroy` the suffixed stacks (for example `BookInventoryServiceStack-ab`, `AuthenticationStack-ab`). They use `DESTROY`, so everything is removed.
- If you did the CI/CD part: delete the `Bookstore-GitHub-Actions-Role` role and the OIDC provider in IAM.
- Delete the AWS Budget if no longer needed.
- (Optional) Delete the `CDKToolkit` stack and the `cdk-...-assets-<account>-<region>` bucket if CDK is not used for other projects.

### 5.7.5 Summary

| Resource | Deleted |
|---|---|
| BookInventoryServiceStack | ⬜ |
| AuthenticationStack | ⬜ |
| 2 S3 buckets | ⬜ |
| DynamoDB table `BookInventory` | ⬜ |
| State machine | ⬜ |
| Log groups | ⬜ |
| IAM role/OIDC provider (if any) | ⬜ |

{{% notice tip %}}
Check **Billing → Bills** or **Cost Explorer** after about 24 hours to confirm nothing is still being charged.
{{% /notice %}}
