---
title : "Giám sát và truy vết"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.6.1. </b> "
---

### 5.6.1.1 Những gì đã có sẵn

| Thành phần | Cấu hình trong dự án |
|---|---|
| Lambda log | Log JSON có cấu trúc từ **Powertools Logging**, mỗi Lambda một log group, giữ **1 ngày** (`LogRetention = ONE_DAY`) |
| API Gateway | Access log JSON (`JsonWithStandardFields`) vào log group riêng, execution log mức `INFO` |
| Metric | **Powertools Metrics** ghi metric tuỳ chỉnh (có `CaptureColdStart`) theo namespace của từng service |
| Tracing | **X-Ray** bật cho Lambda (`Tracing.ACTIVE`), API Gateway (`TracingEnabled`) và state machine |
| Lỗi bất đồng bộ | Mỗi Lambda có **SQS DLQ** `<Tên>FunctionDLQ` |

### 5.6.1.2 Xem log bằng CloudWatch Logs Insights

1. Mở **CloudWatch → Logs → Logs Insights**.
2. Chọn các log group `/aws/lambda/AddBook`, `/aws/lambda/CognitoAuthorizer`...
3. Chạy truy vấn tìm lỗi:

   ```text
   fields @timestamp, level, message, service
   | filter level = "Error" or @message like /Exception/
   | sort @timestamp desc
   | limit 50
   ```

4. Truy vấn xem quyết định phân quyền của authorizer:

   ```text
   fields @timestamp, message
   | filter message like /Authorization decision/
   | sort @timestamp desc
   ```

<!-- Ảnh minh hoạ: Logs Insights kết quả truy vấn Authorization decision -->

### 5.6.1.3 Xem trace trong AWS X-Ray

1. Mở **CloudWatch → X-Ray traces → Trace map**.
2. Trace map hiển thị chuỗi **API Gateway → Lambda Authorizer → Verified Permissions** và **API Gateway → Lambda → DynamoDB / S3**.
3. Chọn một trace để xem thời gian từng đoạn, ví dụ thời gian cold start của Lambda .NET.

<!-- Ảnh minh hoạ: X-Ray trace map -->

### 5.6.1.4 Đề xuất cải tiến

| Đề xuất | Cách làm |
|---|---|
| Giữ log lâu hơn | Đổi `RetentionDays.ONE_DAY` thành `ONE_MONTH` trong `LambdaFunction.cs` |
| Cảnh báo DLQ | CloudWatch Alarm khi `ApproximateNumberOfMessagesVisible > 0` trên các queue DLQ, gửi qua SNS email |
| Cảnh báo API | Alarm trên metric `5XXError` và `Latency` (p95) của API Gateway |
| Cảnh báo workflow | Alarm trên `ExecutionsFailed` của state machine `BookInventory-ImageValidation` |
| Dashboard | CloudWatch Dashboard gồm số request, lỗi 4xx/5xx, thời gian xử lý Lambda, số execution Step Functions |
