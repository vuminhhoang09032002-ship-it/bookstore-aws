---
title : "Week 3 Worklog"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 1.3. </b> "
---

**Dates:** 26/10/2026 – 30/10/2026 &emsp; **Topic:** Serverless foundations: Lambda and API Gateway

### Week 3 goals

* Understand the serverless model and pay-per-use pricing.
* Write a .NET 8 Lambda and expose it through API Gateway.

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | Study AWS Lambda: .NET 8 runtime, handlers, memory/timeout, cold starts, environment variables | 26/10/2026 | 27/10/2026 | <https://docs.aws.amazon.com/lambda/latest/dg/lambda-csharp.html> |
| Wed | Study API Gateway REST APIs: resources, methods, stages, Lambda proxy integration | 28/10/2026 | 29/10/2026 | <https://docs.aws.amazon.com/apigateway/> |
| Fri | **Lab:** write a C# Lambda returning JSON, attach it to API Gateway, read logs in CloudWatch | 30/10/2026 | 30/10/2026 | <https://docs.aws.amazon.com/cloudwatch/> |

### Week 3 results

* Deployed a first API backed by a .NET 8 Lambda.
* Understood how Lambda proxy integration passes requests and responses.
* Can read Lambda logs and errors in CloudWatch Logs.
