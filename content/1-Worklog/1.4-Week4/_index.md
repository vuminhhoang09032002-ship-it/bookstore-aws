---
title : "Worklog Tuần 4"
date : 2026-12-16
weight : 4
chapter : false
pre : " <b> 1.4. </b> "
---

**Thời gian:** 02/11/2026 – 06/11/2026 &emsp; **Chủ đề:** DynamoDB và phân tích ứng dụng Bob's Used Books

### Mục tiêu tuần 4

* Nắm cách mô hình dữ liệu trên DynamoDB.
* Phân tích ứng dụng monolith Bob's Used Books và chọn phạm vi dự án.

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | Tìm hiểu DynamoDB: partition key, sort key, GSI, on-demand, truy vấn Query vs Scan | 02/11/2026 | 03/11/2026 | <https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/> |
| 4 | Đọc mã nguồn ứng dụng mẫu Bob's Used Books (.NET monolith), xác định các domain | 04/11/2026 | 05/11/2026 | <https://github.com/aws-samples/bobs-used-bookstore-sample> |
| 6 | Thống nhất trong nhóm: tách microservice **BookInventory** thành serverless | 06/11/2026 | 06/11/2026 |  |

### Kết quả đạt được tuần 4

* Thiết kế bảng `BookInventory` với khoá chính `BookId` và GSI theo tháng (`yyyyMM`) để phân trang danh sách sách.
* Hiểu các phần của monolith và lý do chọn BookInventory làm dịch vụ tách đầu tiên.
* Có danh sách yêu cầu chức năng: xem, tìm kiếm, thêm, sửa sách và tải ảnh bìa.
