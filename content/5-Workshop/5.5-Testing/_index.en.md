---
title : "Testing the Application"
date : 2026-12-16
weight : 5
chapter : false
pre : " <b> 5.5. </b> "
---

### Objectives

- Create a Cognito user, assign a role and get an access token.
- Test the 5 Book Inventory API endpoints, including permission-denied cases.
- Test the cover image flow: presigned URL → S3 → Step Functions → Rekognition → CloudFront.

### Contents

1. [Create a Cognito User and Get a Token](5.5.1-cognito-user/)
2. [Test the Book Inventory API](5.5.2-book-api/)
3. [Test the Image Upload and Moderation Flow](5.5.3-image-workflow/)

{{% notice info %}}
You can use **Postman** or PowerShell `Invoke-RestMethod`. The examples below use PowerShell so they are easy to copy.
{{% /notice %}}
