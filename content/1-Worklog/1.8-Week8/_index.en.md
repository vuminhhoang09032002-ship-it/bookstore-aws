---
title : "Week 8 Worklog"
date : 2026-12-16
weight : 8
chapter : false
pre : " <b> 1.8. </b> "
---

**Dates:** 30/11/2026 – 04/12/2026 &emsp; **Topic:** API code, unit tests and reliability

### Week 8 goals

* Complete the 5 BookInventory APIs.
* Write and run unit tests and add error handling.

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | Complete the `ListBook`, `SearchBook`, `AddBook`, `UpdateBook`, `GetCoverPageUploadApi` Lambdas | 30/11/2026 | 02/12/2026 | <https://docs.aws.amazon.com/lambda/latest/dg/lambda-csharp.html> |
| Wed | Write xUnit unit tests for the Service and Api layers; `dotnet build`, `dotnet test` | 02/12/2026 | 03/12/2026 |  |
| Fri | Add an SQS dead-letter queue per Lambda and enable AWS X-Ray tracing | 04/12/2026 | 04/12/2026 | <https://docs.aws.amazon.com/xray/> |

### Week 8 results

* The solution builds with 0 errors; unit tests: Service 5/5, Api 22/22 passed.
* Each Lambda has its own DLQ, so failures are not lost.
* Requests can be traced end to end with X-Ray.
