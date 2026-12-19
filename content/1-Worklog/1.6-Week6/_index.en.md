---
title : "Week 6 Worklog"
date : 2026-12-16
weight : 6
chapter : false
pre : " <b> 1.6. </b> "
---

**Dates:** 16/11/2026 – 20/11/2026 &emsp; **Topic:** Authorisation and infrastructure as code with AWS CDK

### Week 6 goals

* Fine-grained authorisation with Amazon Verified Permissions.
* Define infrastructure with AWS CDK (C#).

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | Study Amazon Verified Permissions and the Cedar policy language | 16/11/2026 | 17/11/2026 | <https://docs.aws.amazon.com/verifiedpermissions/> |
| Tue | Study API Gateway REQUEST Lambda authorizers combining Cognito and Verified Permissions | 17/11/2026 | 18/11/2026 | <https://docs.aws.amazon.com/apigateway/> |
| Thu | Learn AWS CDK v2 in C#: App, Stack, Construct, `cdk synth`, `cdk bootstrap`, `cdk deploy` | 19/11/2026 | 20/11/2026 | <https://docs.aws.amazon.com/cdk/v2/guide/> |

### Week 6 results

* Wrote Cedar policies: anonymous users can only read; Customers can add/update books and upload images; Admins can update books.
* Understood the flow: API Gateway → Lambda authorizer → validate JWT → ask Verified Permissions → Allow/Deny.
* Split the infrastructure into 2 stacks: `AuthenticationStack` and `BookInventoryServiceStack`.
