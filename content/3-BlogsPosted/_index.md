---
title : "Các bài blog đã đăng"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 3. </b> "
---

Trong quá trình làm dự án, nhóm viết lại những gì học được thành các bài blog để chia sẻ trên nhóm [AWS Study Group](https://www.facebook.com/groups/awsstudygroupfcj).

### [Blog 1 – Phân quyền API serverless bằng Amazon Verified Permissions và Cedar](3.1-blog1/)
Thay vì viết `if (user.IsAdmin)` rải rác trong code, bài viết trình bày cách đưa quy tắc phân quyền ra ngoài thành chính sách Cedar, để Lambda authorizer của API Gateway hỏi Amazon Verified Permissions trước mỗi request.

### [Blog 2 – Tự động kiểm duyệt ảnh tải lên với S3, EventBridge, Step Functions và Rekognition](3.2-blog2/)
Bài viết mô tả luồng xử lý ảnh bìa sách hướng sự kiện: client tải ảnh thẳng lên S3 bằng presigned URL, sau đó Step Functions tự kiểm duyệt, resize và phân phối ảnh qua CloudFront.

### [Blog 3 – Hạ tầng dưới dạng code với AWS CDK cho lập trình viên .NET](3.3-blog3/)
Bài viết chia sẻ kinh nghiệm dùng AWS CDK bằng C#: chia stack, chia sẻ tham số qua SSM Parameter Store, tạo môi trường riêng cho từng thành viên và dọn dẹp tài nguyên.
