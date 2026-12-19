---
title : "Blog 1"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 3.1. </b> "
---

## Authorising serverless APIs with Amazon Verified Permissions and Cedar

**Post link:** *(add the link to the AWS Study Group post)*

### The problem

In traditional applications, authorisation rules are scattered through the code: one place checks `IsAdmin`, another checks ownership. When a rule changes, many places must be edited and redeployed. It becomes hard to answer a simple question: *"Who can do what?"*

### Our approach in Bob's Used Bookstore

The team split authorisation into 3 layers:

1. **Amazon Cognito** authenticates users and issues JWTs. The user's group is in the `cognito:groups` claim (Admin or Customer).
2. The API Gateway **Lambda authorizer** (REQUEST type) reads the `Authorization` header, HTTP method and path, then validates the JWT signature.
3. **Amazon Verified Permissions** stores policies written in **Cedar**. The authorizer asks *"may this principal perform this action on this resource?"* and gets Allow or Deny.

The Cedar policy CDK generates for the Customer group (one policy per role):

```
permit(
  principal in BookInventoryApi::UserGroup::"<userPoolId>|Customer",
  action in [BookInventoryApi::Action::"post /books",
             BookInventoryApi::Action::"put /books/{id}",
             BookInventoryApi::Action::"get /books/{id}/{fileName}"],
  resource
);
```

### Results

| Case | Result |
|---|---|
| No `Authorization` header | API Gateway returns **401** |
| Invalid or expired token | Authorizer returns Deny → **403** |
| Admin calls `POST /books` | No permitting policy → **403** |
| Customer calls `POST /books` | Allow → **201** |

### Lessons learned

- Authorisation rules live in one place, read like text and are easy to review.
- A new role only needs a new policy, not changes to business Lambdas.
- Include `httpMethod` and `path` in the authorizer's identity sources; otherwise API Gateway reuses a cached result from a previous request for a different path.
