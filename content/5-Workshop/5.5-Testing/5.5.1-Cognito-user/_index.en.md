---
title : "Create a Cognito User and Get a Token"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.5.1. </b> "
---

### 5.5.1.1 Create a user

```powershell
$POOL   = "<UserPoolId>"
$CLIENT = "<ClientId>"

aws cognito-idp admin-create-user --user-pool-id $POOL --username john@example.com `
  --user-attributes Name="given_name",Value="john" Name="family_name",Value="smith"

aws cognito-idp admin-set-user-password --user-pool-id $POOL --username john@example.com `
  --password "Passw0rd1" --permanent
```

The password needs at least 6 characters with lowercase letters and digits (user pool password policy).

### 5.5.1.2 Assign a role

**Option 1 – CLI:**

```powershell
aws cognito-idp admin-add-user-to-group --user-pool-id $POOL --username john@example.com --group-name Customer
```

**Option 2 – Console:**

1. Open **Amazon Cognito → User pools → book-store-users**.
2. In the **Users** tab, click `john@example.com`.
3. Under **Group memberships**, choose **Add user to group** and pick `Customer`.

To test authorization, also create a second user (for example `admin@example.com`) in the `Admin` group.

### 5.5.1.3 Get an access token

```powershell
$TOKEN = aws cognito-idp admin-initiate-auth --user-pool-id $POOL --client-id $CLIENT `
  --auth-flow ADMIN_NO_SRP_AUTH `
  --auth-parameters USERNAME=john@example.com,PASSWORD=Passw0rd1 `
  --query "AuthenticationResult.AccessToken" --output text
```

{{% notice note %}}
API Gateway passes the **access token** to the Lambda Authorizer, which uses Verified Permissions to authorize. Send the token in the `Authorization` header **without** `Bearer` (the authorizer strips that prefix if present). Tokens expire after **1 hour**.
{{% /notice %}}
