---
title : "Worklog Tuần 9"
date : 2026-12-16
weight : 9
chapter : false
pre : " <b> 1.9. </b> "
---

**Thời gian:** 07/12/2026 – 11/12/2026 &emsp; **Chủ đề:** Triển khai, kiểm thử hệ thống và CI/CD

### Mục tiêu tuần 9

* Triển khai 2 stack lên AWS và kiểm thử toàn bộ hệ thống.
* Tự động hoá với GitHub Actions.

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | `cdk bootstrap`, deploy `AuthenticationStack` rồi `BookInventoryServiceStack`; môi trường riêng bằng `STACK_POSTFIX` | 07/12/2026 | 08/12/2026 | <https://docs.aws.amazon.com/cdk/v2/guide/> |
| 4 | Tạo user Customer/Admin, kiểm thử 5 API, phân quyền (401/403), luồng tải ảnh | 09/12/2026 | 10/12/2026 | <https://docs.aws.amazon.com/apigateway/> |
| 6 | Viết workflow GitHub Actions build, test và deploy | 11/12/2026 | 11/12/2026 | <https://docs.github.com/actions> |

### Kết quả đạt được tuần 9

* Hệ thống chạy trên AWS, các kịch bản kiểm thử được ghi lại ở [mục 5.5](../../5-workshop/5.5-testing/).
* Hiểu sự khác nhau giữa 401 (thiếu token) và 403 (bị authorizer từ chối).
* Có pipeline CI/CD mẫu cho dự án.
