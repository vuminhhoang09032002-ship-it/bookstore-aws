---
title : "Triển khai hạ tầng bằng AWS CDK"
date : 2026-12-16
weight : 4
chapter : false
pre : " <b> 5.4. </b> "
---

### Mục tiêu

Sau phần này, toàn bộ hệ thống Bob's Used Bookstore Serverless sẽ chạy trên tài khoản AWS của bạn, gồm:

- Cognito User Pool với 2 nhóm Admin / Customer.
- REST API với 5 endpoint, có Lambda authorizer và Verified Permissions.
- Bảng DynamoDB, 2 bucket S3, CloudFront, workflow kiểm duyệt ảnh.

### Tổng quan

Dự án gồm **2 stack CloudFormation** và phải deploy theo thứ tự, vì stack 2 đọc thông tin Cognito từ SSM Parameter Store do stack 1 ghi:

| Thứ tự | Stack | Mã nguồn | Tài nguyên chính |
|---|---|---|---|
| 1 | `AuthenticationStack` | `cdk/src/AuthenticationStack` | Cognito User Pool `book-store-users`, app client `api-login`, nhóm `Admin`, `Customer`, 2 tham số SSM |
| 2 | `BookInventoryServiceStack` | `cdk/src/BookInventoryApiStack` | DynamoDB, S3, CloudFront, Lambda, API Gateway, Verified Permissions, Step Functions, EventBridge, SQS DLQ |

Các bước:

1. [Deploy AuthenticationStack](5.4.1-authentication-stack/)
2. [Deploy BookInventoryServiceStack](5.4.2-book-inventory-stack/)
3. [Kiểm tra tài nguyên và lấy Outputs](5.4.3-verify-resources/)
4. [Môi trường riêng với postfix](5.4.4-postfix-environment/)
