---
title : "Test the Book Inventory API"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 5.5.2. </b> "
---

Set the API URL (from the `BookInventoryService-APIEndpointOutput` output, without the trailing `/`):

```powershell
$API = "https://<api-id>.execute-api.ap-southeast-1.amazonaws.com/prod"
```

### 5.5.2.1 Add a book – `POST /books` (Customer)

```powershell
$body = @{
  name = "2020: The Apocalypse"; author = "Li Juan"; bookType = "Hardcover"
  condition = "Like New"; genre = "Mystery, Thriller & Suspense"
  publisher = "Astral Publishing"; year = 2024; isbn = "6556784356"
  summary = "Bobs used book serverless"; price = 5; quantity = 10
} | ConvertTo-Json

$BOOK_ID = (Invoke-RestMethod "$API/books" -Method Post `
  -Headers @{ Authorization = $TOKEN } -ContentType "application/json" -Body $body).Data
$BOOK_ID
```

Expected: **201 Created**; the body looks like `{"Message":"Created","Data":"<BookId>"}`. The item appears in the `BookInventory` DynamoDB table.

### 5.5.2.2 Get a book – `GET /books/{id}` (public)

```powershell
Invoke-RestMethod "$API/books/$BOOK_ID"
```

Expected: **200 OK** with the book; **404** if the id does not exist.

### 5.5.2.3 List books with pagination – `GET /books` (public)

```powershell
$page1 = Invoke-RestMethod "$API/books?pageSize=2&cursor=null"
$page1.Data.Books
$page2 = Invoke-RestMethod "$API/books?pageSize=2&cursor=$([uri]::EscapeDataString($page1.Data.Cursor))"
```

- `pageSize`: items per page (default 10).
- `cursor=null` returns the first page; pass the response's `cursor` to get the next one.
- An empty `cursor` (`""`) means there are no more pages.

### 5.5.2.4 Update a book – `PUT /books/{id}` (Customer, Admin)

```powershell
$update = @{
  bookId = $BOOK_ID; name = "2020: The Apocalypse"; author = "Li Juan"; bookType = "Hardcover"
  condition = "Good"; genre = "Mystery, Thriller & Suspense"; publisher = "Astral Publishing"
  year = 2024; isbn = "6556784356"; summary = "Updated"; price = 4; quantity = 8
} | ConvertTo-Json

Invoke-WebRequest "$API/books/$BOOK_ID" -Method Put `
  -Headers @{ Authorization = $TOKEN } -ContentType "application/json" -Body $update
```

Expected: **204 No Content**; **404** if the book does not exist.

### 5.5.2.5 Authorization tests

| # | Scenario | Expected |
|---|---|---|
| 1 | `POST /books` without an `Authorization` header | **401 Unauthorized** |
| 2 | `POST /books` with an **Admin** user's token | **403 Forbidden** (only Customer may add books) |
| 3 | `PUT /books/{id}` with an **Admin** token | **204 No Content** |
| 4 | `GET /books`, `GET /books/{id}` without a token | **200 OK** |
| 5 | Expired or tampered token | **403 Forbidden** (the authorizer returns Deny) |
| 6 | `POST /books` missing `name` or with `price = 0` | **400 Bad Request** with validation messages (FluentValidation) |

### 5.5.2.6 Summary

| Endpoint | Success status | Result |
|---|---|---|
| `POST /books` | 201 | ⬜ |
| `GET /books/{id}` | 200 | ⬜ |
| `GET /books` | 200 | ⬜ |
| `PUT /books/{id}` | 204 | ⬜ |
| `GET /books/{id}/{fileName}` | 200 | ⬜ (see 5.5.3) |

{{% notice tip %}}
Fill the "Result" column with ✅ or ❌ from your own test run and add screenshots as evidence.
{{% /notice %}}
