# Chạy và test API trên máy (không cần AWS)

API chạy bằng **Lambda Test Tool** (http://localhost:5050), dữ liệu lưu trong **DynamoDB Local** (http://localhost:8000).
Không cần tài khoản AWS và không phát sinh chi phí.

## Các file

| File | Dùng để |
|---|---|
| [start-dynamodb.ps1](start-dynamodb.ps1) | Bật DynamoDB Local (Terminal 1) |
| [run-api.ps1](run-api.ps1) | Đặt biến môi trường, tạo bảng `BookInventory`, mở Lambda Test Tool (Terminal 2) |
| [AddBook.json](../src/BookInventory/BookInventory.Api/.lambda-test-tool/SavedRequests/AddBook.json) | Request mẫu: thêm sách |
| [ListBooks.json](../src/BookInventory/BookInventory.Api/.lambda-test-tool/SavedRequests/ListBooks.json) | Request mẫu: danh sách sách |
| [GetBook.json](../src/BookInventory/BookInventory.Api/.lambda-test-tool/SavedRequests/GetBook.json) | Request mẫu: xem 1 sách theo id |

Ba file `.json` nằm trong `.lambda-test-tool/SavedRequests`, nên Test Tool tự hiện chúng trong ô **Example Requests**.

## Bước 0: Cài đặt (làm một lần)

| Cần có | Kiểm tra | Cài |
|---|---|---|
| .NET 8 SDK | `dotnet --list-sdks` có `8.0.x` | `winget install Microsoft.DotNet.SDK.8` |
| Java 17+ | `java -version` | `winget install Microsoft.OpenJDK.17` |
| AWS CLI v2 | `aws --version` | `winget install Amazon.AWSCLI` |
| Lambda Test Tool | `dotnet tool list -g` có `amazon.lambda.testtool-8.0` | `dotnet tool install -g Amazon.Lambda.TestTool-8.0` |
| DynamoDB Local | có file `D:\Downloads\dynamodb-local\DynamoDBLocal.jar` | Tải [dynamodb_local_latest.zip](https://d1ni2b6xgvw0s0.cloudfront.net/v2.x/dynamodb_local_latest.zip), giải nén vào `D:\Downloads\dynamodb-local` |

## Bước 1: Build và chạy unit test

```powershell
cd D:\Downloads\bookstore-aws
dotnet build BobsBookStore.sln
dotnet test BobsBookStore.sln --filter "FullyQualifiedName!~IntegrationTests"
```

Kết quả đúng: 27 test pass. Bỏ `--filter` thì 9 integration test sẽ lỗi nếu máy không có Docker.

## Bước 2: Bật DynamoDB Local (Terminal 1)

```powershell
cd D:\Downloads\bookstore-aws
powershell -ExecutionPolicy Bypass -File local\start-dynamodb.ps1
```

Thấy dòng `Port: 8000` là đã chạy. **Để cửa sổ này mở.**

## Bước 3: Chạy API (Terminal 2)

Mở terminal mới:

```powershell
cd D:\Downloads\bookstore-aws
powershell -ExecutionPolicy Bypass -File local\run-api.ps1
```

Script sẽ tạo bảng `BookInventory` nếu chưa có, rồi mở trình duyệt ở http://localhost:5050.

## Bước 4: Test trên http://localhost:5050

Với mỗi request, làm theo thứ tự:
1. Ô **Function**: chọn function.
2. Ô **Example Requests**: chọn file mẫu tương ứng.
3. Bấm **Execute Function**.
4. Xem kết quả ở ô **Response**.

| Thứ tự | Function | Request mẫu | Kết quả đúng |
|---|---|---|---|
| 1 | `AddBook` | AddBook | `statusCode` 200/201, body có id sách |
| 2 | `ListBooks` | ListBooks | `statusCode` 200, thấy cuốn sách vừa thêm |
| 3 | `GetBook` | GetBook (sửa `REPLACE_WITH_BOOK_ID` thành id ở bước 1, cả 2 chỗ) | `statusCode` 200, đúng cuốn sách |
| 4 | `GetBook` | GetBook với id bừa | `statusCode` 404 |
| 5 | `AddBook` | AddBook, xoá `name` trong body | `statusCode` 400 (validation) |

Có thể xem dữ liệu trong bảng bằng lệnh:

```powershell
aws dynamodb scan --table-name BookInventory --endpoint-url http://localhost:8000
```

## Bước 5: Tắt

- Terminal 2: `Ctrl+C` (tắt Test Tool).
- Terminal 1: `Ctrl+C` (tắt DynamoDB Local, **dữ liệu mất**).

## Giới hạn khi chạy local

- **Không kiểm tra quyền:** gọi thẳng function, không qua API Gateway hay authorizer, nên không cần token.
- **Không test được** `UpdateBook` theo quyền, presigned URL và luồng duyệt ảnh: các phần này cần S3, Rekognition, Step Functions thật. Muốn test thì deploy lên AWS (xem [aws.md](../aws.md)).
- Khi Test Tool đang chạy, `dotnet build` và `dotnet test` báo lỗi `MSB3027 ... file is locked`: tắt Test Tool trước.

## Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| `Không kết nối được DynamoDB Local` | Chưa chạy Bước 2, hoặc Terminal 1 đã bị tắt |
| `running scripts is disabled on this system` | Chạy bằng `powershell -ExecutionPolicy Bypass -File ...` như trên |
| `dotnet-lambda-test-tool-8.0 does not exist` | Chưa cài Test Tool (Bước 0), hoặc phải mở lại terminal |
| Response `500` kèm `TABLE_NAME was not defined` | Mở Test Tool bằng `run-api.ps1`, không chạy `dotnet lambda-test-tool-8.0` trực tiếp |
| Response `500` kèm `Requested resource not found` | Bảng chưa có: chạy lại `run-api.ps1` |
