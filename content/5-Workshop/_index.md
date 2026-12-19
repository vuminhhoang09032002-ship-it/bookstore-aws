---
title : "Workshop"
date : 2026-12-16
weight : 5
chapter : false
pre : " <b> 5. </b> "
---

# Hiện đại hoá ứng dụng .NET với kiến trúc Serverless trên AWS – Bob's Used Bookstore

### Tổng quan

Workshop này trình bày cách xây dựng, triển khai và vận hành microservice **BookInventory** của hệ thống bán sách cũ *Bob's Used Bookstore* theo kiến trúc **serverless**. Toàn bộ hạ tầng được mô tả bằng mã (Infrastructure as Code) với **AWS CDK viết bằng C#**, chia thành 2 stack CloudFormation:

- **AuthenticationStack**: Amazon Cognito User Pool, nhóm người dùng `Admin` / `Customer`.
- **BookInventoryServiceStack**: API Gateway, Lambda (.NET 8), DynamoDB, S3, CloudFront, Step Functions, EventBridge, Amazon Verified Permissions.

### Tóm tắt kiến trúc

| Lớp | Dịch vụ AWS | Vai trò |
|---|---|---|
| Xác thực | Amazon Cognito | Quản lý người dùng, cấp JWT access token |
| Phân quyền | Lambda Authorizer + Amazon Verified Permissions | Kiểm tra token và quyền theo role (Cedar policy) |
| API | Amazon API Gateway (REST, Regional) | Cổng vào cho 5 endpoint `/books` |
| Xử lý | AWS Lambda (.NET 8, Lambda Annotations, Powertools) | Logic nghiệp vụ thêm / sửa / xem / liệt kê sách, tạo presigned URL |
| Dữ liệu | Amazon DynamoDB | Bảng `BookInventory` (on-demand) + GSI1 |
| Lưu trữ ảnh | Amazon S3 + Amazon CloudFront | Bucket ảnh gốc, bucket ảnh đã duyệt, CDN phân phối ảnh |
| Xử lý bất đồng bộ | EventBridge + Step Functions + Rekognition | Kiểm duyệt nội dung ảnh, resize, publish |
| Giám sát | CloudWatch Logs, CloudWatch Metrics, AWS X-Ray, SQS DLQ | Log, metric tuỳ chỉnh, tracing, lưu sự kiện lỗi |

### Nội dung

1. [Giới thiệu](5.1-workshop-overview/)
2. [Các bước chuẩn bị](5.2-prerequisite/)
3. [Cấu trúc mã nguồn](5.3-source-code/)
4. [Triển khai hạ tầng bằng AWS CDK](5.4-deploy/)
5. [Kiểm thử ứng dụng](5.5-testing/)
6. [Giám sát, CI/CD và chi phí](5.6-operations/)
7. [Dọn dẹp tài nguyên](5.7-cleanup/)
