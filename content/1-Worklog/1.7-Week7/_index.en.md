---
title : "Week 7 Worklog"
date : 2026-12-16
weight : 7
chapter : false
pre : " <b> 1.7. </b> "
---

**Dates:** 23/11/2026 – 27/11/2026 &emsp; **Topic:** Cover image pipeline: S3, EventBridge, Step Functions, Rekognition

### Week 7 goals

* Build an automated cover image upload and moderation pipeline.
* Serve images through CloudFront.

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | Presigned URLs let clients upload straight to S3; S3 sends events to EventBridge | 23/11/2026 | 24/11/2026 | <https://docs.aws.amazon.com/eventbridge/> |
| Wed | Step Functions: moderate with Rekognition (`DetectModerationLabels`), resize to 400x600, delete the original | 25/11/2026 | 26/11/2026 | <https://docs.aws.amazon.com/step-functions/> |
| Fri | CloudFront with an Origin Access Identity to serve images from a private bucket | 27/11/2026 | 27/11/2026 | <https://docs.aws.amazon.com/cloudfront/> |

### Week 7 results

* Understood the event-driven design: S3 → EventBridge → Step Functions.
* Inappropriate images are blocked by Rekognition; valid ones are resized and moved to the published bucket.
* Images are reachable only through CloudFront; buckets stay private.
