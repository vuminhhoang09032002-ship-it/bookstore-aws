---
title : "Test the Image Upload and Moderation Flow"
date : 2026-12-16
weight : 3
chapter : false
pre : " <b> 5.5.3. </b> "
---

### 5.5.3.1 Get a presigned URL – `GET /books/{id}/{fileName}` (Customer)

```powershell
$UPLOAD_URL = (Invoke-RestMethod "$API/books/$BOOK_ID/cover.jpg" -Headers @{ Authorization = $TOKEN }).Data
$UPLOAD_URL
```

| Case | Result |
|---|---|
| `.jpg` / `.png` file, book exists | **200 OK**, `Data` is the presigned URL (expires after 5 minutes, configurable with `EXPIRY_DURATION`) |
| Other extension (for example `.gif`) | **400** `Only .jpg and .png file is allowed` |
| Unknown `BookId` | **404** `Book not found for id ...` |

### 5.5.3.2 Upload the image to S3

The presigned URL is signed with a `Content-Type`, so the upload must send **the same** header (`image/jpeg` for `.jpg`, `image/png` for `.png`):

```powershell
Invoke-WebRequest -Uri $UPLOAD_URL -Method Put -InFile .\cover.jpg -ContentType "image/jpeg"
```

Result: **200 OK**; the image is stored at `s3://bookinventoryservice-coverpage-images-<account>-<region>/<BookId>/cover.jpg`.

### 5.5.3.3 Follow the workflow in Step Functions

1. Open **Step Functions → State machines → BookInventory-ImageValidation**.
2. In **Executions**, open the newest execution (EventBridge starts it a few seconds after the upload).
3. In **Graph view**, a valid image goes green through `ValidateImage` → `ResizeImage` → `Delete-Image` and ends at `Image-validation-workflow-Successful`.

### 5.5.3.4 Check the results

| Check | Expected |
|---|---|
| Raw image bucket | `<BookId>/cover.jpg` is deleted (the bucket is versioned, so older versions remain under *Show versions*) |
| Published bucket | `<BookId>/cover.jpg` exists at 400x600 with `Content-Type: image/jpeg` |
| CloudFront | `https://<distribution>.cloudfront.net/<BookId>/cover.jpg` shows the image in a browser |

### 5.5.3.5 Rejected image case

Upload an image with banned content (Rekognition labels: *Explicit Nudity, Suggestive, Violence, Visually Disturbing, Rude Gestures, Drugs, Tobacco, Alcohol, Gambling, Hate Symbols*):

- The execution ends **Failed** at `Image-Safe-Check`.
- The image **stays** in the raw bucket for manual review and never reaches the published bucket.

{{% notice note %}}
The EventBridge rule only matches `.png`, `.PNG`, `.jpg`, `.JPG`. A `.jpeg` file does not trigger the workflow; the API also only issues presigned URLs for `.jpg` and `.png`.
{{% /notice %}}
