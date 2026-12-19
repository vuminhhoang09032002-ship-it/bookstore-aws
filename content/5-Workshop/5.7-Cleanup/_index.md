---
title : "Dọn dẹp tài nguyên"
date : 2026-12-16
weight : 7
chapter : false
pre : " <b> 5.7. </b> "
---

Sau khi hoàn thành workshop, hãy xoá tài nguyên để tránh phát sinh chi phí. Xoá **theo thứ tự ngược lại** với lúc deploy.

### 5.7.1 Xoá BookInventoryServiceStack

```powershell
cdk destroy BookInventoryServiceStack --force `
  --app "dotnet run --project cdk/src/BookInventoryApiStack/BookInventoryApiStack.csproj"
```

### 5.7.2 Xoá AuthenticationStack

```powershell
cdk destroy AuthenticationStack --force `
  --app "dotnet run --project cdk/src/AuthenticationStack/AuthenticationStack.csproj"
```

Cũng có thể xoá 2 stack trong **CloudFormation console** (chọn stack → **Delete**), xoá `BookInventoryServiceStack` trước.

### 5.7.3 Xoá tài nguyên được giữ lại (RETAIN)

Ở môi trường không có postfix, các tài nguyên sau **không** bị xoá cùng stack:

| Tài nguyên | Cách xoá |
|---|---|
| S3 `bookinventoryservice-coverpage-images-<account>-<region>` | **Empty** bucket (bao gồm mọi phiên bản cũ vì bucket bật versioning), sau đó **Delete** |
| S3 `bookinventoryservice-published-image-<account>-<region>` | Tương tự như trên |
| DynamoDB `BookInventory` | **DynamoDB → Tables → Delete table** |
| Step Functions `BookInventory-ImageValidation` | **Step Functions → State machines → Delete** |
| CloudWatch log group của API Gateway và Lambda (nếu còn) | **CloudWatch → Log groups → Delete** |

Bằng CLI:

```powershell
$ACCOUNT = aws sts get-caller-identity --query Account --output text
$REGION  = $Env:AWS_REGION
foreach ($b in "bookinventoryservice-coverpage-images-$ACCOUNT-$REGION", "bookinventoryservice-published-image-$ACCOUNT-$REGION") {
  # Xoá mọi phiên bản và delete marker rồi xoá bucket
  aws s3api list-object-versions --bucket $b --output json --query '{Objects: Versions[].{Key:Key,VersionId:VersionId}}' | Out-File -Encoding ascii versions.json
  aws s3api delete-objects --bucket $b --delete file://versions.json
  aws s3api list-object-versions --bucket $b --output json --query '{Objects: DeleteMarkers[].{Key:Key,VersionId:VersionId}}' | Out-File -Encoding ascii markers.json
  aws s3api delete-objects --bucket $b --delete file://markers.json
  aws s3 rb "s3://$b"
}
aws dynamodb delete-table --table-name BookInventory
```

{{% notice warning %}}
Thao tác trên xoá **vĩnh viễn** dữ liệu sách và ảnh bìa. Chỉ chạy khi chắc chắn không còn cần dữ liệu. Nếu bucket rỗng, lệnh `delete-objects` sẽ báo lỗi, có thể bỏ qua.
{{% /notice %}}

### 5.7.4 Các tài nguyên khác

- Môi trường postfix: `cdk destroy` các stack có hậu tố (ví dụ `BookInventoryServiceStack-ab`, `AuthenticationStack-ab`). Những stack này dùng `DESTROY` nên được xoá sạch.
- Nếu đã làm phần CI/CD: xoá role `Bookstore-GitHub-Actions-Role` và OIDC provider trong IAM.
- Xoá AWS Budget nếu không cần nữa.
- (Tuỳ chọn) Xoá stack `CDKToolkit` và bucket asset `cdk-...-assets-<account>-<region>` nếu không dùng CDK cho dự án khác.

### 5.7.5 Tổng kết

| Tài nguyên | Đã xoá |
|---|---|
| BookInventoryServiceStack | ⬜ |
| AuthenticationStack | ⬜ |
| 2 bucket S3 | ⬜ |
| Bảng DynamoDB `BookInventory` | ⬜ |
| State machine | ⬜ |
| Log groups | ⬜ |
| IAM role/OIDC provider (nếu có) | ⬜ |

{{% notice tip %}}
Kiểm tra lại **Billing → Bills** hoặc **Cost Explorer** sau khoảng 24 giờ để chắc chắn không còn phát sinh chi phí.
{{% /notice %}}
