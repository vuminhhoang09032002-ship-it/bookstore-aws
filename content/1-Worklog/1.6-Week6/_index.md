---
title : "Worklog Tuần 6"
date : 2026-12-16
weight : 6
chapter : false
pre : " <b> 1.6. </b> "
---

**Thời gian:** 16/11/2026 – 20/11/2026 &emsp; **Chủ đề:** Phân quyền và hạ tầng dưới dạng code với AWS CDK

### Mục tiêu tuần 6

* Phân quyền chi tiết bằng Amazon Verified Permissions.
* Định nghĩa hạ tầng bằng AWS CDK (C#).

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | Tìm hiểu Amazon Verified Permissions và ngôn ngữ chính sách Cedar | 16/11/2026 | 17/11/2026 | <https://docs.aws.amazon.com/verifiedpermissions/> |
| 3 | Tìm hiểu Lambda authorizer (REQUEST) của API Gateway, kết hợp Cognito + Verified Permissions | 17/11/2026 | 18/11/2026 | <https://docs.aws.amazon.com/apigateway/> |
| 5 | Học AWS CDK v2 với C#: App, Stack, Construct, `cdk synth`, `cdk bootstrap`, `cdk deploy` | 19/11/2026 | 20/11/2026 | <https://docs.aws.amazon.com/cdk/v2/guide/> |

### Kết quả đạt được tuần 6

* Viết được chính sách Cedar: khách chưa đăng nhập chỉ được đọc; Customer được thêm/sửa sách và tải ảnh; Admin được sửa sách.
* Hiểu luồng: API Gateway → Lambda authorizer → kiểm tra JWT → hỏi Verified Permissions → Allow/Deny.
* Tách hạ tầng thành 2 stack: `AuthenticationStack` và `BookInventoryServiceStack`.
