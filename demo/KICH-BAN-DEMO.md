# Kịch bản quay video demo: Bob's Used Bookstore Serverless

Thời lượng dự kiến: 12–14 phút, 15 cảnh. Lệnh terminal nằm trong [demo-commands.ps1](demo-commands.ps1); kịch bản ghi rõ dùng khối nào.

| Phần | Cảnh | Nội dung |
|---|---|---|
| Giới thiệu | 1–2 | Kiến trúc, cấu trúc code |
| Build và deploy | 3–5 | Unit test, CI/CD GitHub Actions, hạ tầng CloudFormation |
| Demo chức năng | 6–9 | Cognito, frontend (xem, đăng nhập, thêm, sửa, upload ảnh), phân quyền qua API |
| Phía sau | 10–13 | DynamoDB, Step Functions + Rekognition, S3, CloudWatch log và alarm |
| Kết | 14–15 | Trang báo cáo workshop, tổng kết |

---

## A. Chuẩn bị (làm trước khi bấm quay, KHÔNG quay)

| # | Việc | Kiểm tra |
|---|---|---|
| 1 | Hai stack đang chạy trên AWS | `aws cloudformation describe-stacks --query "Stacks[].[StackName,StackStatus]" --output text` → `AuthenticationStack`, `BookInventoryServiceStack` đều `..._COMPLETE` |
| 2 | Bảng DynamoDB trống để demo rõ ràng | Console → DynamoDB → Explore items → `BookInventory`: không có item (có thì xoá) |
| 3 | Tắt Lambda Test Tool nếu đang chạy (cửa sổ chạy `run-api.ps1`: `Ctrl+C`) | Nếu không, CẢNH 3 báo lỗi `MSB3027 ... file is locked` |
| 4 | Mở **terminal A** (PowerShell), chạy khối **CHUẨN BỊ** trong `demo-commands.ps1` | In ra `POOL=`, `CLIENT=`, `API=` có giá trị. Lệnh `admin-create-user` báo `UsernameExistsException` là bình thường (user đã có) |
| 5 | Mở **terminal F**, bật frontend: `python -m http.server 3000 --directory D:\Downloads\bookstore-aws\frontend` | Mở http://localhost:3000 thấy trang "Bob's Used Bookstore". Phải đúng cổng 3000 (CORS chỉ cho phép origin này) |
| 6 | Trình duyệt tab 1: http://localhost:3000, **chưa đăng nhập** (nếu đã đăng nhập thì bấm Đăng xuất) | |
| 7 | Trình duyệt tab 2: AWS Console, region **Asia Pacific (Singapore) ap-southeast-1**. Mở sẵn: CloudFormation, Cognito, DynamoDB, Step Functions, S3, CloudWatch | |
| 8 | Trình duyệt tab 3: GitHub repo → tab **Actions**, mở sẵn lần chạy **Deploy** thành công gần nhất | |
| 9 | Trình duyệt tab 4: https://vuminhhoang09032002-ship-it.github.io/bookstore-aws/ | |
| 10 | VS Code mở `D:\Downloads\bookstore-aws`, mở sẵn `img.png` | |
| 11 | Có ảnh bìa `.jpg` ở `D:\Downloads\bookstore-aws\demo\cover.jpg` | Đã có sẵn (648x1000) |
| 12 | Tắt thông báo, phóng to chữ terminal (Ctrl + lăn chuột) và trình duyệt (Ctrl +) | |

> Token Cognito hết hạn sau 1 giờ. Nếu chuẩn bị xong mà quay muộn, chạy lại khối **CẢNH 7** trong terminal A trước CẢNH 9.

---

## B. Kịch bản quay

### CẢNH 1: Giới thiệu kiến trúc (≈ 45 giây)
**Màn hình:** VS Code, `img.png` toàn màn hình.

**Hành động:** rê chuột theo luồng: Client → API Gateway → Lambda authorizer (Cognito) → Lambda → DynamoDB; rồi nhánh S3 → EventBridge → Step Functions → Rekognition → S3 published.

**Lời thoại:**
> "Đây là Bob's Used Bookstore phiên bản serverless trên AWS, backend viết bằng .NET 8, hạ tầng định nghĩa bằng AWS CDK. Hệ thống gồm API Gateway, các Lambda function, DynamoDB lưu sách, Cognito để đăng nhập và phân quyền, và một luồng Step Functions dùng Rekognition kiểm duyệt ảnh bìa. Tất cả được deploy tự động bằng GitHub Actions."

---

### CẢNH 2: Cấu trúc code (≈ 45 giây)
**Màn hình:** VS Code, thanh Explorer.

**Hành động:**
1. Mở `src/BookInventory`: chỉ `BookInventory.Api` (các API), `BookInventory.Authorization` (kiểm tra token), `BookInventory.ImageWorkflow` (xử lý ảnh).
2. Mở `src/BookInventory/BookInventory.Api/Functions.cs`, cuộn tới dòng `[RestApi(LambdaHttpMethod.Post, "/books")]`.
3. Mở `cdk/src`: chỉ `AuthenticationStack` và `BookInventoryApiStack`.
4. Chỉ thư mục `frontend/` và file `.github/workflows/deploy.yml`.

**Lời thoại:**
> "Mỗi API là một Lambda function, khai báo bằng Lambda Annotations. Hạ tầng chia thành 2 stack CDK: AuthenticationStack tạo Cognito, BookInventoryServiceStack tạo API, Lambda, DynamoDB, S3, Step Functions và alarm. Thư mục frontend là giao diện web, còn deploy.yml là pipeline CI/CD."

---

### CẢNH 3: Chạy unit test (≈ 30 giây)
**Màn hình:** terminal A.

**Hành động:** chạy:
```powershell
dotnet test BobsBookStore.sln --filter "FullyQualifiedName!~IntegrationTests"
```
Chờ tới dòng `Passed!`.

**Lời thoại:**
> "Chạy unit test trên máy: 27 test đều pass. Pipeline CI cũng chạy đúng bộ test này trước mỗi lần deploy."

---

### CẢNH 4: CI/CD với GitHub Actions (≈ 1 phút)
**Màn hình:** tab 3 (GitHub Actions).

**Hành động:**
1. Chỉ danh sách các lần chạy **Deploy** màu xanh.
2. Mở lần chạy gần nhất → job `deploy` → chỉ lần lượt các bước: `configure-aws-credentials`, `dotnet test`, `cdk deploy AuthenticationStack`, `cdk deploy BookInventoryServiceStack`.
3. Quay lại VS Code, mở `.github/workflows/deploy.yml`, chỉ dòng `role-to-assume: ${{ vars.AWS_ROLE_ARN }}` và `environment: Product`.

**Lời thoại:**
> "Mỗi lần push lên nhánh main, GitHub Actions tự chạy test rồi deploy cả 2 stack. Pipeline đăng nhập AWS bằng OIDC: GitHub xin một role tạm thời, không lưu access key nào trong GitHub. Role này chỉ tin đúng repo này và environment Product, và chỉ được dùng các role deploy của CDK."

---

### CẢNH 5: Hạ tầng trên AWS (≈ 45 giây)
**Màn hình:** tab 2 → CloudFormation.

**Hành động:**
1. Chỉ **Stacks**: `CDKToolkit`, `AuthenticationStack`, `BookInventoryServiceStack`.
2. Bấm `BookInventoryServiceStack` → tab **Resources**: cuộn nhanh (Lambda, DynamoDB, S3, StateMachine, Alarm...).
3. Tab **Outputs**: chỉ URL API.

**Lời thoại:**
> "CloudFormation quản lý toàn bộ tài nguyên: 10 Lambda function, API Gateway, bảng DynamoDB, 2 bucket S3, Step Functions, hàng đợi lỗi SQS và các alarm CloudWatch. Đây là URL của API."

---

### CẢNH 6: Cognito: người dùng và nhóm quyền (≈ 30 giây)
**Màn hình:** tab 2 → Cognito → User pools → `book-store-users`.

**Hành động:**
1. Tab **Users**: chỉ user `qn992227@gmail.com`.
2. Tab **Groups**: chỉ 2 nhóm `Admin`, `Customer`; bấm `Customer` → thấy user trong nhóm.

**Lời thoại:**
> "Có 2 nhóm quyền. Customer được thêm sách, sửa sách và upload ảnh bìa; Admin chỉ được sửa sách. Người chưa đăng nhập chỉ xem được danh sách. Tài khoản demo thuộc nhóm Customer."

---

### CẢNH 7: Frontend: xem sách và đăng nhập (≈ 45 giây)
**Màn hình:** tab 1 (http://localhost:3000).

**Hành động:**
1. Chỉ trang khi chưa đăng nhập: có danh sách sách ("Chưa có sách nào"), **không có** form thêm sách.
2. Nhập email `qn992227@gmail.com` và mật khẩu → **Đăng nhập**.
3. Chỉ góc phải: tên user kèm `(Customer)`; form **Thêm sách** hiện ra.

**Lời thoại:**
> "Trang web gọi thẳng API trên AWS. Khi chưa đăng nhập chỉ xem được sách. Đăng nhập qua Cognito xong, trang đọc nhóm quyền từ token: user này thuộc Customer nên thấy form thêm sách."

---

### CẢNH 8: Frontend: thêm, sửa sách, upload ảnh bìa (≈ 1 phút 30 giây)
**Màn hình:** tab 1.

**Hành động:**
1. Điền form **Thêm sách** (ví dụ: *2020: The Apocalypse*, tác giả *Li Juan*, NXB *Astral Publishing*, ISBN *6556784356*, thể loại *Văn học*, năm *2024*, giá *5*, số lượng *10*, tóm tắt *Demo book*) → **Lưu**.
2. Chỉ thông báo xanh "Đã thêm sách (id ...)" và cuốn sách mới trong danh sách. **Nhớ 4 ký tự đầu của id** để tìm ở các cảnh sau.
3. Bấm **Sửa** ở dòng sách → đổi giá thành *8* → **Lưu** → thấy "Đã cập nhật sách", giá trong bảng đổi thành 8.
4. Bấm **Ảnh bìa** → chọn `D:\Downloads\bookstore-aws\demo\cover.jpg` → **Tải lên** → thấy "Đã tải ảnh lên...".

**Lời thoại:**
> "Thêm một cuốn sách: API kiểm tra token, kiểm tra quyền Customer, kiểm tra dữ liệu rồi lưu vào DynamoDB. Sửa giá cũng tương tự. Với ảnh bìa, API không nhận file mà trả về một presigned URL của S3 có hạn dùng; trình duyệt upload thẳng lên S3, không đi qua Lambda."

---

### CẢNH 9: Phân quyền ở tầng API (≈ 45 giây)
**Màn hình:** terminal A.

**Hành động:**
1. Chạy khối **CẢNH 6** → kết quả `HTTP status: 401`.
2. Chạy khối **CẢNH 7** → in ra đầu token `eyJ...`.
3. Chạy khối **CẢNH 9** → bảng danh sách có cuốn vừa thêm ở CẢNH 8.

**Lời thoại:**
> "Phân quyền không chỉ nằm ở giao diện. Gọi thẳng API thêm sách mà không có token thì Lambda authorizer trả về 401. Đăng nhập lấy access token thì gọi được. Còn API xem danh sách thì ai cũng gọi được."

---

### CẢNH 10: Dữ liệu trong DynamoDB (≈ 30 giây)
**Màn hình:** tab 2 → DynamoDB → Explore items → `BookInventory`.

**Hành động:** bấm **Run** → mở item vừa tạo → chỉ `BookId` trùng id ở CẢNH 8 và `Price` = 8.

**Lời thoại:**
> "Sách được lưu trong DynamoDB, đúng id và giá đã sửa."

---

### CẢNH 11: Kiểm duyệt ảnh bằng Step Functions (≈ 1 phút)
**Màn hình:** tab 2 → Step Functions → `BookInventory-ImageValidation` → **Executions**.

**Hành động:**
1. Refresh: thấy execution mới trạng thái **Succeeded**.
2. Mở execution → **Graph view**: các bước xanh.
3. Bấm bước kiểm duyệt (Rekognition) và bước resize để xem input/output.

**Lời thoại:**
> "Ngay khi ảnh vào S3, EventBridge kích hoạt Step Functions. Bước đầu dùng Amazon Rekognition kiểm tra nội dung không phù hợp. Ảnh an toàn thì Lambda resize về 400x600 và chuyển sang bucket ảnh đã duyệt."

---

### CẢNH 12: Ảnh trong S3 (≈ 30 giây)
**Màn hình:** tab 2 → S3.

**Hành động:**
1. Bucket `bookinventory-coverpage-images-...` → thư mục id sách → `cover.jpg` gốc (≈ 66 KB).
2. Bucket `bookinventory-published-image-...` → cùng thư mục → `cover.jpg` đã resize (nhỏ hơn).

**Lời thoại:**
> "Ảnh gốc nằm ở bucket upload, ảnh đã duyệt và resize nằm ở bucket published. Bucket published để private; khi tài khoản được dùng CloudFront thì ảnh sẽ được phát qua CDN."

---

### CẢNH 13: Giám sát: log và alarm (≈ 45 giây)
**Màn hình:** tab 2 → CloudWatch.

**Hành động:**
1. **Log groups** → `/aws/lambda/AddBook` → log stream mới nhất → chỉ dòng log JSON của lần thêm sách.
2. **Alarms** → **All alarms**: chỉ 3 alarm `BookInventory-LambdaErrors`, `BookInventory-DLQMessages`, `BookInventory-Api5xx` đều **OK**.

**Lời thoại:**
> "Mọi Lambda ghi log có cấu trúc qua Powertools. Có 3 alarm: Lambda bị lỗi, hàng đợi lỗi có message, và API trả lỗi 5xx. Hiện tất cả đều OK."

---

### CẢNH 14: Trang báo cáo workshop (≈ 20 giây)
**Màn hình:** tab 4 (GitHub Pages).

**Hành động:** cuộn trang chủ, mở 1 mục trong menu trái.

**Lời thoại:**
> "Báo cáo workshop viết bằng Hugo, cũng được GitHub Actions tự build và đăng lên GitHub Pages mỗi khi cập nhật."

---

### CẢNH 15: Kết (≈ 20 giây)
**Màn hình:** VS Code, `img.png`.

**Lời thoại:**
> "Tóm lại: hệ thống chạy hoàn toàn serverless, chỉ tốn tiền khi có request; phân quyền bằng Cognito ở cả giao diện và API; ảnh bìa được kiểm duyệt tự động; và mọi thay đổi được test, deploy tự động qua GitHub Actions. Cảm ơn mọi người đã theo dõi."

---

## C. Nếu có sự cố khi quay

| Hiện tượng | Xử lý |
|---|---|
| Frontend báo `Không tải được danh sách: Failed to fetch` | Mở trang không đúng `http://localhost:3000` (CORS chặn), hoặc terminal F đã tắt |
| Frontend báo `Đăng nhập lỗi: Incorrect username or password` | Sai mật khẩu; mật khẩu đúng nằm trong khối CHUẨN BỊ |
| Frontend báo `Lưu lỗi: 400: ...` | Thiếu trường bắt buộc (tóm tắt, giá > 0...) |
| Frontend báo lỗi `401` sau khi đăng nhập lâu | Token hết hạn (1 giờ): bấm Đăng xuất rồi đăng nhập lại |
| Frontend gặp lỗi không khắc phục kịp | Làm luồng bằng terminal A: khối CẢNH 7 → CẢNH 8 → CẢNH 9 → CẢNH 11 |
| CẢNH 3 báo `MSB3027 ... file is locked` | Lambda Test Tool còn chạy: `Ctrl+C` ở cửa sổ đó (mục A.3) |
| Terminal: khối CẢNH 8 báo `401` | Token hết hạn: chạy lại khối CẢNH 7 |
| CẢNH 11 không thấy execution | Đợi thêm 30 giây rồi refresh |
| Biến `$API`, `$TOKEN` rỗng | Đang ở terminal khác: quay lại terminal A, hoặc chạy lại khối CHUẨN BỊ |

## D. Sau khi quay xong

- Xoá sách demo nếu muốn bảng sạch: Console → DynamoDB → Explore items → chọn item → **Actions → Delete items**.
- Tắt frontend: `Ctrl+C` ở terminal F.
- Hạ tầng cứ để chạy: không có request thì gần như không tốn tiền (nằm trong Free plan).
