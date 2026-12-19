---
title : "Blogs Posted"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 3. </b> "
---

During the project the team turned what it learned into blog posts to share in the [AWS Study Group](https://www.facebook.com/groups/awsstudygroupfcj).

### [Blog 1 – Authorising serverless APIs with Amazon Verified Permissions and Cedar](3.1-blog1/)
Instead of scattering `if (user.IsAdmin)` through the code, this post shows how to move authorisation rules into Cedar policies, so the API Gateway Lambda authorizer asks Amazon Verified Permissions before every request.

### [Blog 2 – Automatic moderation of uploaded images with S3, EventBridge, Step Functions and Rekognition](3.2-blog2/)
This post describes the event-driven cover image pipeline: the client uploads straight to S3 with a presigned URL, then Step Functions moderates, resizes and serves the image through CloudFront.

### [Blog 3 – Infrastructure as code with AWS CDK for .NET developers](3.3-blog3/)
This post shares lessons from using AWS CDK in C#: splitting stacks, sharing values through SSM Parameter Store, per-member environments and cleaning up resources.
