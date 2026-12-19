---
title : "Deploy Infrastructure with AWS CDK"
date : 2026-12-16
weight : 4
chapter : false
pre : " <b> 5.4. </b> "
---

### Objectives

After this section, the whole Bob's Used Bookstore Serverless system runs in your AWS account:

- A Cognito User Pool with Admin / Customer groups.
- A REST API with 5 endpoints, a Lambda authorizer and Verified Permissions.
- A DynamoDB table, 2 S3 buckets, CloudFront and the image moderation workflow.

### Overview

The project has **2 CloudFormation stacks** that must be deployed in order, because stack 2 reads Cognito details from SSM Parameter Store written by stack 1:

| Order | Stack | Source | Main resources |
|---|---|---|---|
| 1 | `AuthenticationStack` | `cdk/src/AuthenticationStack` | Cognito User Pool `book-store-users`, app client `api-login`, `Admin` and `Customer` groups, 2 SSM parameters |
| 2 | `BookInventoryServiceStack` | `cdk/src/BookInventoryApiStack` | DynamoDB, S3, CloudFront, Lambda, API Gateway, Verified Permissions, Step Functions, EventBridge, SQS DLQ |

Steps:

1. [Deploy AuthenticationStack](5.4.1-authentication-stack/)
2. [Deploy BookInventoryServiceStack](5.4.2-book-inventory-stack/)
3. [Verify Resources and Retrieve Outputs](5.4.3-verify-resources/)
4. [Isolated Environment with a Postfix](5.4.4-postfix-environment/)
