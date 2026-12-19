# Frontend (trang tĩnh)

Trang HTML/JS gọi thẳng API đã deploy trên AWS. Không cần build.

| File | Nội dung |
|---|---|
| [config.js](config.js) | API URL, UserPoolId, ClientId (lấy từ output của stack, xem [aws.md](../aws.md) mục 6) |
| [index.html](index.html) | Giao diện |
| [app.js](app.js) | Đăng nhập Cognito (SRP, thư viện `amazon-cognito-identity-js` từ CDN), gọi API, tải ảnh bìa |

## Chạy

```powershell
cd D:\Downloads\bookstore-aws\frontend
python -m http.server 3000
```

Mở http://localhost:3000. Phải đúng cổng **3000**: API chỉ cho phép CORS từ origin trong `allowedOrigin` của [cdk.json](../cdk.json).

## Tạo tài khoản để thử

Trang chỉ có đăng nhập. Tạo user và gán group bằng AWS CLI (hoặc Cognito console):

```powershell
$pool = "ap-southeast-1_jHkoAfnmk"
aws cognito-idp admin-create-user --user-pool-id $pool --username ban@example.com --user-attributes Name=email,Value=ban@example.com Name=email_verified,Value=true --message-action SUPPRESS
aws cognito-idp admin-set-user-password --user-pool-id $pool --username ban@example.com --password "MatKhau-Manh-123!" --permanent
aws cognito-idp admin-add-user-to-group --user-pool-id $pool --username ban@example.com --group-name Customer
```

| Group | Được làm |
|---|---|
| (không đăng nhập) | Xem danh sách sách |
| `Customer` | Thêm, sửa sách, tải ảnh bìa |
| `Admin` | Sửa, xóa sách |

## Giới hạn

- Ảnh bìa được kiểm duyệt (Rekognition) và resize, nhưng bucket ảnh đã duyệt là private và chưa có CloudFront, nên trang chưa hiển thị ảnh. Cột "Ảnh bìa" dựa trên trường `CoverImage`, hiện workflow chưa ghi trường này.
- Chưa có đăng ký tài khoản trên trang.
- Đổi domain của frontend: sửa `allowedOrigin` trong `cdk.json` rồi push lên `main` để deploy lại.
