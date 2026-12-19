---
title : "Blog 2"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 3.2. </b> "
---

## Automatic moderation of uploaded images with S3, EventBridge, Step Functions and Rekognition

**Post link:** *(add the link to the AWS Study Group post)*

### The problem

Sellers need to upload cover images. Images can be large, badly proportioned or even inappropriate. Sending them through API Gateway and Lambda hits payload limits and wastes Lambda run time.

### The pipeline

1. The client calls `GET /books/{id}/{fileName}` to get a **presigned URL** (valid for 5 minutes, signed with the `Content-Type`).
2. The client uploads the image **straight to S3** with `PUT`, bypassing Lambda.
3. S3 sends an *Object Created* event to **Amazon EventBridge**; the `BookInventoryImageUpload-Rule` rule starts the state machine.
4. **AWS Step Functions** (`BookInventory-ImageValidation`):
   - Calls **Amazon Rekognition** `DetectModerationLabels`. Images with inappropriate labels are rejected.
   - Resizes valid images to **400x600** and stores them in the published bucket.
   - Deletes the original.
5. Images are served through **Amazon CloudFront** with an Origin Access Identity; buckets are not public.

### Why Step Functions?

- Each step is a small Lambda that is easy to test on its own.
- Retries and error branches are declared, not hand-written.
- Every execution's history is visible in the console, which helps debugging.

### Lessons learned

- The presigned URL must be signed with the right `Content-Type` (`image/jpeg`, `image/png`); S3 rejects uploads with a different header.
- With bucket versioning on, clean-up must also delete old versions.
- Most of the cost is Rekognition, billed per image.
