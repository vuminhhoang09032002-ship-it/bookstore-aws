# Kịch bản quay video demo: Bob's Used Bookstore Serverless

Thời lượng dự kiến: 8–10 phút. Lệnh dùng khi quay nằm trong [demo-commands.ps1](demo-commands.ps1), đánh số theo CẢNH.

---

## A. Chuẩn bị (làm trước khi bấm quay, KHÔNG quay)

| # | Việc | Kiểm tra |
|---|---|---|
| 1 | Hai stack đã deploy trên AWS | `aws cloudformation describe-stacks --query "Stacks[].[StackName,StackStatus]" --output text` → `AuthenticationStack` và `BookInventoryServiceStack` đều `CREATE_COMPLETE` |
| 2 | Chép 1 ảnh `.jpg` thật (ảnh bìa sách, < 1 MB) vào `D:\Downloads\bookstore-aws\demo\cover.jpg` | File tồn tại |
| 3 | Mở **terminal A** (PowerShell), chạy khối **CHUẨN BỊ** trong `demo-commands.ps1` | In ra `POOL=`, `CLIENT=`, `API=` có giá trị; tạo user không lỗi |
| 4 | Mở sẵn trình duyệt, đăng nhập AWS Console, chọn region **Asia Pacific (Singapore) ap-southeast-1** | |
| 5 | Mở sẵn các tab Console: CloudFormation, API Gateway, Lambda, DynamoDB (Explore items → `BookInventory`), Cognito, S3, Step Functions, CloudWatch | |
| 6 | Mở VS Code tại `D:\Downloads\bookstore-aws`, mở sẵn `img.png` và `README.md` | |
| 7 | Tắt thông báo, phóng to chữ terminal (Ctrl + lăn chuột) và trình duyệt (Ctrl +) | |
| 8 | Bảng DynamoDB trống (nếu đã test trước thì xoá item cũ trong Explore items) để demo rõ ràng | |

> Token Cognito hết hạn sau 1 giờ. Nếu chuẩn bị xong mà quay muộn, chạy lại khối CẢNH 7 trước khi quay.

---

## B. Kịch bản quay

### CẢNH 1: Giới thiệu (≈ 45 giây)
**Màn hình:** VS Code, mở `img.png` (sơ đồ kiến trúc).

**Hành động:**
1. Mở `img.png` toàn màn hình.
2. Rê chuột lần lượt theo luồng: Client → API Gateway → Lambda authorizer (Cognito) → Lambda → DynamoDB; rồi nhánh S3 → EventBridge → Step Functions → Rekognition → S3 published.

**Lời thoại gợi ý:**
> "Đây là Bob's Used Bookstore phiên bản serverless trên AWS, viết bằng .NET 8, hạ tầng định nghĩa bằng AWS CDK. Microservice BookInventory gồm API Gateway, các Lambda function, DynamoDB lưu sách, Cognito để xác thực và phân quyền, và một luồng Step Functions dùng Rekognition để kiểm duyệt ảnh bìa."

---

### CẢNH 2: Cấu trúc code (≈ 45 giây)
**Màn hình:** VS Code, thanh Explorer.

**Hành động:**
1. Mở thư mục `src/BookInventory`: chỉ nhanh `BookInventory.Api` (các API), `BookInventory.Authorization` (kiểm tra token), `BookInventory.ImageWorkflow` (xử lý ảnh).
2. Mở `src/BookInventory/BookInventory.Api/Functions.cs`, cuộn tới các dòng `[RestApi(LambdaHttpMethod.Post, "/books")]`.
3. Mở thư mục `cdk/src`: chỉ `AuthenticationStack` và `BookInventoryApiStack`.

**Lời thoại gợi ý:**
> "Mỗi API là một Lambda function, khai báo bằng Lambda Annotations. Hạ tầng chia thành 2 stack CDK: AuthenticationStack tạo Cognito, BookInventoryServiceStack tạo API, Lambda, DynamoDB, S3 và Step Functions."

---

### CẢNH 3: Chạy unit test (≈ 30 giây)
**Màn hình:** terminal B (terminal mới, KHÔNG phải terminal A).

**Hành động:** gõ và chạy:
```powershell
cd D:\Downloads\bookstore-aws
dotnet test BobsBookStore.sln --filter "FullyQualifiedName!~IntegrationTests"
```
Chờ tới dòng `Passed!`.

**Lời thoại gợi ý:**
> "Trước khi deploy, chạy unit test: 27 test đều pass."

---

### CẢNH 4: Hạ tầng đã deploy trên AWS (≈ 1 phút)
**Màn hình:** AWS Console → CloudFormation.

**Hành động:**
1. Chỉ danh sách **Stacks**: `AuthenticationStack`, `BookInventoryServiceStack` ở trạng thái `CREATE_COMPLETE`.
2. Bấm `BookInventoryServiceStack` → tab **Resources**: cuộn nhanh qua danh sách (Lambda, DynamoDB, S3, StateMachine...).
3. Tab **Outputs**: chỉ URL API.
4. *(tuỳ chọn)* Chiếu terminal có dòng `cdk deploy ...` và kết quả `✅ BookInventoryServiceStack` (cuộn lên trong terminal đã deploy, hoặc chụp màn hình trước).

**Lời thoại gợi ý:**
> "Toàn bộ hạ tầng được deploy bằng 2 lệnh `cdk deploy`. CloudFormation tạo ra các tài nguyên này. Đây là URL của API."

---

### CẢNH 5: Cognito: user và nhóm quyền (≈ 30 giây)
**Màn hình:** Console → Cognito → User pools → `book-store-users`.

**Hành động:**
1. Tab **Users**: chỉ user `john@example.com`.
2. Tab **Groups**: chỉ 2 nhóm `Admin`, `Customer`; bấm `Customer` → thấy john trong nhóm.

**Lời thoại gợi ý:**
> "Người dùng đăng nhập qua Cognito. Có 2 nhóm quyền: Customer được thêm sách, sửa sách và upload ảnh; Admin được sửa sách. User john thuộc nhóm Customer."

---

### CẢNH 6: Gọi API không có token → bị chặn (≈ 30 giây)
**Màn hình:** terminal A.

**Hành động:** dán và chạy khối **CẢNH 6**.

**Kết quả trên màn hình:** `HTTP status: 401`

**Lời thoại gợi ý:**
> "Thử thêm sách mà không đăng nhập: API Gateway gọi Lambda authorizer, không có token nên trả về 401 Unauthorized."

---

### CẢNH 7: Đăng nhập lấy token (≈ 20 giây)
**Màn hình:** terminal A.

**Hành động:** dán và chạy khối **CẢNH 7**.

**Kết quả trên màn hình:** một chuỗi `eyJ...` (40 ký tự đầu của token).

**Lời thoại gợi ý:**
> "Đăng nhập bằng tài khoản john, Cognito trả về access token."

---

### CẢNH 8: Thêm sách có token → thành công (≈ 30 giây)
**Màn hình:** terminal A.

**Hành động:** dán và chạy khối **CẢNH 8**.

**Kết quả trên màn hình:** `Message : Created`, `Data : <id sách>` và dòng `BOOK_ID=...`

**Lời thoại gợi ý:**
> "Gửi lại request kèm token. Authorizer kiểm tra john thuộc nhóm Customer nên cho phép, sách được tạo và trả về id."

---

### CẢNH 9: Xem sách (≈ 30 giây)
**Màn hình:** terminal A.

**Hành động:** dán và chạy khối **CẢNH 9**.

**Kết quả trên màn hình:** bảng có cuốn "2020: The Apocalypse", rồi chi tiết của cuốn đó.

**Lời thoại gợi ý:**
> "API danh sách và xem chi tiết thì ai cũng gọi được, không cần token."

---

### CẢNH 10: Dữ liệu trong DynamoDB (≈ 30 giây)
**Màn hình:** Console → DynamoDB → Explore items → `BookInventory`.

**Hành động:**
1. Bấm **Run** (hoặc refresh) → thấy item mới.
2. Bấm vào item để mở chi tiết, chỉ `BookId` trùng với id ở CẢNH 8.

**Lời thoại gợi ý:**
> "Dữ liệu được lưu trong bảng DynamoDB, đúng với id API vừa trả về."

---

### CẢNH 11: Upload ảnh bìa (≈ 40 giây)
**Màn hình:** terminal A.

**Hành động:** dán và chạy khối **CẢNH 11**.

**Kết quả trên màn hình:** đầu URL `https://bookinventory-coverpage-images-...`, rồi `StatusCode : 200`.

**Lời thoại gợi ý:**
> "Để upload ảnh bìa, API tạo một presigned URL của S3 có thời hạn. Client upload thẳng lên S3 bằng URL đó, không đi qua Lambda."

---

### CẢNH 12: Luồng kiểm duyệt ảnh bằng Step Functions (≈ 1 phút)
**Màn hình:** Console → Step Functions → `BookInventory-ImageValidation` → tab **Executions**.

**Hành động:**
1. Refresh: thấy 1 execution mới (đợi 10–30 giây sau CẢNH 11).
2. Bấm vào execution → chỉ **Graph view**: các bước chuyển xanh.
3. Bấm từng bước để thấy input/output (bước kiểm duyệt, bước resize).

**Lời thoại gợi ý:**
> "Ngay khi ảnh vào S3, EventBridge kích hoạt Step Functions. Bước 1 dùng Amazon Rekognition kiểm tra ảnh có nội dung không phù hợp không. Ảnh an toàn thì Lambda resize và chuyển sang bucket published."

---

### CẢNH 13: Ảnh trong S3 (≈ 30 giây)
**Màn hình:** Console → S3.

**Hành động:**
1. Mở bucket `bookinventory-coverpage-images-...` → thư mục `<BOOK_ID>/` → thấy `cover.jpg` gốc.
2. Mở bucket `bookinventory-published-image-...` → thấy ảnh đã resize.

**Lời thoại gợi ý:**
> "Ảnh gốc nằm ở bucket upload, ảnh đã duyệt và resize nằm ở bucket published để frontend sử dụng."

---

### CẢNH 14: Giám sát: log (≈ 30 giây)
**Màn hình:** Console → CloudWatch → Log groups.

**Hành động:**
1. Mở `/aws/lambda/AddBook` → log stream mới nhất.
2. Chỉ dòng log JSON của lần thêm sách ở CẢNH 8.

**Lời thoại gợi ý:**
> "Mọi Lambda ghi log có cấu trúc qua Powertools vào CloudWatch, dùng để theo dõi và tìm lỗi."

---

### CẢNH 15: Kết (≈ 20 giây)
**Màn hình:** quay lại `img.png`.

**Lời thoại gợi ý:**
> "Tóm lại: hệ thống chạy hoàn toàn serverless, chỉ tốn tiền khi có request, phân quyền bằng Cognito, và kiểm duyệt ảnh tự động. Cảm ơn mọi người đã theo dõi."

---

## C. Nếu có sự cố khi quay

| Hiện tượng | Xử lý |
|---|---|
| CẢNH 8 báo `401` | Token hết hạn: chạy lại CẢNH 7 rồi CẢNH 8 |
| CẢNH 8 báo `403` | User chưa vào nhóm `Customer`: chạy lại lệnh `admin-add-user-to-group` trong khối CHUẨN BỊ |
| CẢNH 11 báo `Cannot find path ... cover.jpg` | Chưa chép ảnh vào `demo\cover.jpg` (mục A.2) |
| CẢNH 11 upload báo `403 SignatureDoesNotMatch` | Phải giữ `-ContentType "image/jpeg"` đúng như trong file lệnh |
| CẢNH 12 không thấy execution | Đợi thêm 30 giây rồi refresh; ảnh phải có đuôi `.jpg` hoặc `.png` |
| Biến `$API`, `$TOKEN` rỗng | Đang chạy ở terminal khác: quay lại terminal A, hoặc chạy lại khối CHUẨN BỊ |

## D. Sau khi quay xong

Muốn tắt AWS để không phát sinh chi phí: dùng các lệnh "Tắt" (xoá 2 stack, rồi xoá state machine, bảng và 2 bucket).
