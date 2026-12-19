---
title : "Monitoring and Tracing"
date : 2026-12-16
weight : 1
chapter : false
pre : " <b> 5.6.1. </b> "
---

### 5.6.1.1 What is already in place

| Component | Project configuration |
|---|---|
| Lambda logs | Structured JSON logs from **Powertools Logging**, one log group per Lambda, kept **1 day** (`LogRetention = ONE_DAY`) |
| API Gateway | JSON access logs (`JsonWithStandardFields`) to a dedicated log group, `INFO` execution logs |
| Metrics | **Powertools Metrics** custom metrics (with `CaptureColdStart`) per service namespace |
| Tracing | **X-Ray** on Lambda (`Tracing.ACTIVE`), API Gateway (`TracingEnabled`) and the state machine |
| Async failures | Each Lambda has an **SQS DLQ** `<Name>FunctionDLQ` |

### 5.6.1.2 Query logs with CloudWatch Logs Insights

1. Open **CloudWatch → Logs → Logs Insights**.
2. Select log groups such as `/aws/lambda/AddBook`, `/aws/lambda/CognitoAuthorizer`...
3. Query for errors:

   ```text
   fields @timestamp, level, message, service
   | filter level = "Error" or @message like /Exception/
   | sort @timestamp desc
   | limit 50
   ```

4. Query the authorizer's decisions:

   ```text
   fields @timestamp, message
   | filter message like /Authorization decision/
   | sort @timestamp desc
   ```

### 5.6.1.3 View traces in AWS X-Ray

1. Open **CloudWatch → X-Ray traces → Trace map**.
2. The map shows **API Gateway → Lambda Authorizer → Verified Permissions** and **API Gateway → Lambda → DynamoDB / S3**.
3. Open a trace to see per-segment timing, for example .NET Lambda cold starts.

### 5.6.1.4 Suggested improvements

| Suggestion | How |
|---|---|
| Keep logs longer | Change `RetentionDays.ONE_DAY` to `ONE_MONTH` in `LambdaFunction.cs` |
| DLQ alerts | CloudWatch alarm when `ApproximateNumberOfMessagesVisible > 0` on DLQs, notify via SNS email |
| API alerts | Alarms on API Gateway `5XXError` and `Latency` (p95) |
| Workflow alerts | Alarm on `ExecutionsFailed` for `BookInventory-ImageValidation` |
| Dashboard | CloudWatch dashboard with request count, 4xx/5xx errors, Lambda duration, Step Functions executions |
