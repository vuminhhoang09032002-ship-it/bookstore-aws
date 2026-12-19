---
title : "Worklog Tuần 5"
date : 2026-12-16
weight : 5
chapter : false
pre : " <b> 1.5. </b> "
---

**Thời gian:** 09/11/2026 – 13/11/2026 &emsp; **Chủ đề:** Bản đề xuất, kiến trúc và Amazon Cognito

### Mục tiêu tuần 5

* Hoàn thành bản đề xuất (proposal) và sơ đồ kiến trúc.
* Xác thực người dùng với Amazon Cognito.

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | Vẽ sơ đồ kiến trúc, ước tính chi phí, viết proposal | 09/11/2026 | 10/11/2026 | <https://docs.aws.amazon.com/wellarchitected/latest/serverless-applications-lens/> |
| 4 | Tìm hiểu Cognito User Pool, app client, nhóm người dùng, ID/Access token (JWT) | 11/11/2026 | 12/11/2026 | <https://docs.aws.amazon.com/cognito/> |
| 6 | **Thực hành:** tạo user pool có nhóm Admin/Customer, đăng nhập bằng CLI lấy token | 13/11/2026 | 13/11/2026 | <https://docs.aws.amazon.com/cognito/> |

### Kết quả đạt được tuần 5

* Proposal và sơ đồ kiến trúc được nhóm thống nhất (xem [mục 2](../../2-proposal/)).
* Hiểu luồng đăng nhập Cognito và nội dung của JWT (claim `cognito:groups`).
* Lấy được token bằng `aws cognito-idp initiate-auth` để gọi API.
