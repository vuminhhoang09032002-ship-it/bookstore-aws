# Lệnh dùng khi quay demo. KHÔNG chạy cả file một lần:
# copy từng khối (theo số CẢNH trong KICH-BAN-DEMO.md) dán vào terminal.
# Mọi khối phải chạy trong CÙNG một cửa sổ terminal (vì dùng chung biến $POOL, $CLIENT, $API, $TOKEN).

# ===== CHUẨN BỊ (chạy trước khi quay, không cần quay) =====
cd D:\Downloads\bookstore-aws
$POOL   = aws cloudformation describe-stacks --stack-name AuthenticationStack --query "Stacks[0].Outputs[?OutputKey=='UserPoolId'].OutputValue" --output text
$CLIENT = aws cloudformation describe-stacks --stack-name AuthenticationStack --query "Stacks[0].Outputs[?OutputKey=='ClientId'].OutputValue" --output text
$API    = (aws cloudformation describe-stacks --stack-name BookInventoryServiceStack --query "Stacks[0].Outputs[?contains(OutputKey,'Endpoint')].OutputValue | [0]" --output text).TrimEnd('/')
"POOL=$POOL"; "CLIENT=$CLIENT"; "API=$API"

# Tạo user demo (chỉ cần chạy 1 lần sau mỗi lần deploy)
aws cognito-idp admin-create-user --user-pool-id $POOL --username qn992227@gmail.com --message-action SUPPRESS --user-attributes Name="given_name",Value="Quoc Anh" Name="family_name",Value="Nguyen"
aws cognito-idp admin-set-user-password --user-pool-id $POOL --username qn992227@gmail.com --password "Quocanh2003@" --permanent
aws cognito-idp admin-add-user-to-group --user-pool-id $POOL --username qn992227@gmail.com --group-name Customer

$body = '{"name":"2020: The Apocalypse","author":"Li Juan","bookType":"Hardcover","condition":"Like New","genre":"Mystery","publisher":"Astral Publishing","year":2024,"isbn":"6556784356","summary":"Demo book","price":5,"quantity":10}'

# ===== CẢNH 6: Gọi API KHÔNG có token -> bị chặn 401 =====
try { Invoke-RestMethod "$API/books" -Method Post -ContentType "application/json" -Body $body }
catch { if ($_.Exception.Response) { "HTTP status: " + [int]$_.Exception.Response.StatusCode } else { "Lỗi (không gọi được API, kiểm tra biến `$API): " + $_.Exception.Message } }

# ===== CẢNH 7: Đăng nhập Cognito lấy token =====
$TOKEN = aws cognito-idp admin-initiate-auth --user-pool-id $POOL --client-id $CLIENT --auth-flow ADMIN_NO_SRP_AUTH --auth-parameters USERNAME=qn992227@gmail.com,PASSWORD=Quocanh2003@ --query "AuthenticationResult.AccessToken" --output text
$TOKEN.Substring(0, 40) + "..."

# ===== CẢNH 8: Thêm sách CÓ token -> Created =====
$res = Invoke-RestMethod "$API/books" -Method Post -Headers @{ Authorization = $TOKEN } -ContentType "application/json" -Body $body
$res
$BOOK_ID = $res.Data
"BOOK_ID=$BOOK_ID"

# ===== CẢNH 9: Xem danh sách và xem 1 sách (không cần token) =====
(Invoke-RestMethod "$API/books?pageSize=5&cursor=null").Data.Books | Format-Table bookId, name, author, price
(Invoke-RestMethod "$API/books/$BOOK_ID").Data

# ===== CẢNH 11: Lấy link upload ảnh bìa và upload =====
$IMAGE = "D:\Downloads\bookstore-aws\demo\cover.jpg"
$UPLOAD_URL = (Invoke-RestMethod "$API/books/$BOOK_ID/cover.jpg" -Headers @{ Authorization = $TOKEN }).Data
$UPLOAD_URL.Substring(0, 80) + "..."
Invoke-WebRequest $UPLOAD_URL -Method Put -InFile $IMAGE -ContentType "image/jpeg" -UseBasicParsing | Select-Object StatusCode
