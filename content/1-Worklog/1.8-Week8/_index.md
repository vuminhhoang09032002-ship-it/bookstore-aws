---
title : "Worklog Tuần 8"
date : 2026-12-16
weight : 8
chapter : false
pre : " <b> 1.8. </b> "
---

**Thời gian:** 30/11/2026 – 04/12/2026 &emsp; **Chủ đề:** Lập trình API, kiểm thử đơn vị và độ tin cậy

### Mục tiêu tuần 8

* Hoàn thiện 5 API của BookInventory.
* Viết và chạy unit test, thêm cơ chế xử lý lỗi.

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | Hoàn thiện các Lambda `ListBook`, `SearchBook`, `AddBook`, `UpdateBook`, `GetCoverPageUploadApi` | 30/11/2026 | 02/12/2026 | <https://docs.aws.amazon.com/lambda/latest/dg/lambda-csharp.html> |
| 4 | Viết unit test (xUnit) cho tầng Service và Api; `dotnet build`, `dotnet test` | 02/12/2026 | 03/12/2026 |  |
| 6 | Thêm SQS dead-letter queue cho từng Lambda, bật AWS X-Ray tracing | 04/12/2026 | 04/12/2026 | <https://docs.aws.amazon.com/xray/> |

### Kết quả đạt được tuần 8

* Solution build thành công (0 lỗi); unit test: Service 5/5, Api 22/22 đạt.
* Mỗi Lambda có DLQ riêng, lỗi không bị mất.
* Có thể theo dõi request xuyên suốt bằng X-Ray.
