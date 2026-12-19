---
title : "Worklog Tuần 7"
date : 2026-12-16
weight : 7
chapter : false
pre : " <b> 1.7. </b> "
---

**Thời gian:** 23/11/2026 – 27/11/2026 &emsp; **Chủ đề:** Luồng xử lý ảnh bìa: S3, EventBridge, Step Functions, Rekognition

### Mục tiêu tuần 7

* Xây dựng luồng tải và kiểm duyệt ảnh bìa tự động.
* Phân phối ảnh qua CloudFront.

### Công việc trong tuần

| Thứ | Công việc | Ngày bắt đầu | Ngày hoàn thành | Tài liệu |
|---|---|---|---|---|
| 2 | Presigned URL cho phép client tải ảnh thẳng lên S3; S3 gửi sự kiện sang EventBridge | 23/11/2026 | 24/11/2026 | <https://docs.aws.amazon.com/eventbridge/> |
| 4 | Step Functions: kiểm duyệt bằng Rekognition (`DetectModerationLabels`), resize 400x600, xoá ảnh gốc | 25/11/2026 | 26/11/2026 | <https://docs.aws.amazon.com/step-functions/> |
| 6 | CloudFront với Origin Access Identity để phân phối ảnh từ bucket riêng tư | 27/11/2026 | 27/11/2026 | <https://docs.aws.amazon.com/cloudfront/> |

### Kết quả đạt được tuần 7

* Hiểu kiến trúc hướng sự kiện: S3 → EventBridge → Step Functions.
* Ảnh không phù hợp bị Rekognition chặn, ảnh hợp lệ được resize và chuyển sang bucket published.
* Ảnh chỉ truy cập được qua CloudFront, bucket không công khai.
