---
title : "Worklog Tuần 3"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 1.3. </b> "
---

**Thời gian:** 26/10/2026 – 30/10/2026 &emsp; **Chủ đề:** Nền tảng Serverless: Lambda và API Gateway

### Mục tiêu tuần 3

* Hiểu mô hình serverless và tính phí theo mức dùng.
* Viết Lambda bằng .NET 8 và đưa ra ngoài qua API Gateway.

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | Tìm hiểu AWS Lambda: runtime .NET 8, handler, memory/timeout, cold start, biến môi trường | 26/10/2026 | 27/10/2026 | <https://docs.aws.amazon.com/lambda/latest/dg/lambda-csharp.html> |
| 4 | Tìm hiểu API Gateway REST API: resource, method, stage, tích hợp Lambda proxy | 28/10/2026 | 29/10/2026 | <https://docs.aws.amazon.com/apigateway/> |
| 6 | **Thực hành:** viết Lambda C# trả về JSON, gắn vào API Gateway, xem log trên CloudWatch | 30/10/2026 | 30/10/2026 | <https://docs.aws.amazon.com/cloudwatch/> |

### Kết quả đạt được tuần 3

* Triển khai được API đầu tiên chạy bằng Lambda .NET 8.
* Hiểu cách Lambda proxy integration truyền request/response.
* Biết đọc log và lỗi của Lambda trên CloudWatch Logs.
