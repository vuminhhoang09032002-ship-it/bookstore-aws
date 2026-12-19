---
title : "Kiểm thử ứng dụng"
date : 2026-12-16
weight : 5
chapter : false
pre : " <b> 5.5. </b> "
---

### Mục tiêu

- Tạo người dùng trong Cognito, gán role và lấy access token.
- Kiểm thử 5 endpoint của Book Inventory API, bao gồm cả các trường hợp bị từ chối quyền.
- Kiểm thử luồng upload ảnh bìa: presigned URL → S3 → Step Functions → Rekognition → CloudFront.

### Nội dung

1. [Tạo người dùng Cognito và lấy token](5.5.1-cognito-user/)
2. [Kiểm thử Book Inventory API](5.5.2-book-api/)
3. [Kiểm thử luồng upload và kiểm duyệt ảnh](5.5.3-image-workflow/)

{{% notice info %}}
Có thể dùng **Postman** hoặc PowerShell `Invoke-RestMethod`. Các ví dụ dưới đây dùng PowerShell để dễ chép lại.
{{% /notice %}}
