---
title : "Workshop"
date : 2026-12-16
weight : 5
chapter : false
pre : " <b> 5. </b> "
---

# Modernizing a .NET Application with Serverless on AWS – Bob's Used Bookstore

### Overview

This workshop shows how to build, deploy and operate the **BookInventory** microservice of the *Bob's Used Bookstore* system using a **serverless** architecture. All infrastructure is written as code with **AWS CDK in C#**, split into 2 CloudFormation stacks:

- **AuthenticationStack**: Amazon Cognito User Pool, user groups `Admin` / `Customer`.
- **BookInventoryServiceStack**: API Gateway, Lambda (.NET 8), DynamoDB, S3, CloudFront, Step Functions, EventBridge, Amazon Verified Permissions.

### Architecture Summary

| Layer | AWS service | Role |
|---|---|---|
| Authentication | Amazon Cognito | User management, issues JWT access tokens |
| Authorization | Lambda Authorizer + Amazon Verified Permissions | Validates the token and role-based permissions (Cedar policies) |
| API | Amazon API Gateway (REST, Regional) | Entry point for 5 `/books` endpoints |
| Compute | AWS Lambda (.NET 8, Lambda Annotations, Powertools) | Add / update / get / list books, generate presigned URLs |
| Data | Amazon DynamoDB | `BookInventory` table (on-demand) + GSI1 |
| Image storage | Amazon S3 + Amazon CloudFront | Raw image bucket, published image bucket, CDN |
| Async processing | EventBridge + Step Functions + Rekognition | Image moderation, resize, publish |
| Monitoring | CloudWatch Logs, CloudWatch Metrics, AWS X-Ray, SQS DLQ | Logs, custom metrics, tracing, failed events |

### Contents

1. [Introduction](5.1-workshop-overview/)
2. [Prerequisites](5.2-prerequisite/)
3. [Source Code Structure](5.3-source-code/)
4. [Deploy Infrastructure with AWS CDK](5.4-deploy/)
5. [Testing the Application](5.5-testing/)
6. [Monitoring, CI/CD and Cost](5.6-operations/)
7. [Clean Up Resources](5.7-cleanup/)
