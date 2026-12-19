---
title : "Bản đề xuất"
date : 2026-12-16
weight : 2
chapter : false
pre : " <b> 2. </b> "
---

## Bob's Used Bookstore Serverless
#### Hiện đại hoá dịch vụ quản lý kho sách bằng kiến trúc Serverless trên AWS

### 1. Tóm tắt

*Bob's Used Books* là một cửa hàng sách cũ trực tuyến được viết bằng .NET theo kiểu **monolith**: mọi chức năng (kho sách, đơn hàng, khách hàng, quản trị) nằm trong một ứng dụng và một cơ sở dữ liệu. Nhóm **Topup Greenwich** đề xuất tách chức năng **quản lý kho sách (BookInventory)** thành một **microservice serverless** trên AWS, viết bằng **.NET 8** và triển khai hoàn toàn bằng **AWS CDK (C#)**. Dịch vụ mới tự mở rộng theo lượng truy cập, chỉ tính tiền khi có request, có phân quyền chi tiết và tự kiểm duyệt ảnh bìa sách do người dùng tải lên.

### 2. Vấn đề

*Hiện trạng*
- Toàn bộ ứng dụng phải chạy liên tục trên máy chủ, kể cả khi ít người dùng, nên tốn chi phí cố định.
- Muốn sửa một chức năng nhỏ cũng phải build và triển khai lại cả ứng dụng.
- Phân quyền viết trực tiếp trong code, khó thay đổi và khó kiểm tra.
- Ảnh bìa do người bán tải lên không được kiểm duyệt, có thể chứa nội dung không phù hợp; ảnh có kích thước tuỳ ý làm trang chậm.

*Giải pháp*
- Đưa BookInventory ra **API Gateway + AWS Lambda (.NET 8)**, dữ liệu lưu trong **Amazon DynamoDB** chế độ on-demand.
- Xác thực bằng **Amazon Cognito** (nhóm Admin và Customer), phân quyền bằng **Amazon Verified Permissions** với chính sách **Cedar**, tách khỏi code nghiệp vụ.
- Ảnh bìa được tải thẳng lên **Amazon S3** bằng presigned URL. **Amazon EventBridge** kích hoạt **AWS Step Functions** để kiểm duyệt bằng **Amazon Rekognition**, resize về 400x600 rồi phân phối qua **Amazon CloudFront**.
- Toàn bộ hạ tầng là code (CDK), tạo và xoá được bằng một lệnh, có thể dựng thêm môi trường riêng cho từng thành viên.

*Lợi ích*
- Chi phí gần như bằng 0 khi không có truy cập; ước tính khoảng **2 USD/tháng** với lưu lượng thử nghiệm (mục 6).
- Triển khai độc lập, nhanh và lặp lại được.
- Phân quyền rõ ràng, thay đổi chính sách mà không cần sửa code.
- Ảnh bìa an toàn, đồng nhất kích thước, tải nhanh qua CDN.

### 3. Kiến trúc giải pháp

![Kiến trúc tổng thể](/images/5-Workshop/architecture.png?featherlight=false&width=90pc)

*Dịch vụ AWS sử dụng*

| Dịch vụ | Vai trò |
|---|---|
| Amazon API Gateway (REST) | Cổng vào của 5 API, stage `prod` |
| AWS Lambda (.NET 8) | 5 hàm API, 1 Lambda authorizer, 2 hàm xử lý ảnh |
| Amazon DynamoDB | Bảng `BookInventory` (on-demand) với GSI phân trang theo tháng |
| Amazon Cognito | User pool, nhóm Admin/Customer, phát hành JWT |
| Amazon Verified Permissions | Lưu và đánh giá chính sách Cedar cho từng vai trò |
| Amazon S3 | Bucket ảnh gốc và bucket ảnh đã duyệt |
| Amazon EventBridge | Bắt sự kiện ảnh mới tải lên S3 |
| AWS Step Functions | Điều phối kiểm duyệt, resize, xoá ảnh gốc |
| Amazon Rekognition | Phát hiện nội dung không phù hợp trong ảnh |
| Amazon CloudFront | Phân phối ảnh đã duyệt, bucket giữ riêng tư |
| Amazon SQS | Dead-letter queue cho từng Lambda |
| Amazon CloudWatch, AWS X-Ray | Log, metric, cảnh báo, truy vết request |
| AWS Systems Manager Parameter Store | Chia sẻ thông tin Cognito giữa 2 stack |

*Các API*

| Phương thức | Đường dẫn | Quyền |
|---|---|---|
| GET | `/books` | Công khai |
| GET | `/books/{id}` | Công khai |
| POST | `/books` | Customer |
| PUT | `/books/{id}` | Customer, Admin |
| GET | `/books/{id}/{fileName}` | Customer (lấy presigned URL tải ảnh) |

### 4. Triển khai kỹ thuật

*Các giai đoạn*
1. **Tìm hiểu và thiết kế** (tuần 1–5): học dịch vụ AWS nền tảng và serverless, phân tích monolith, vẽ kiến trúc, ước tính chi phí.
2. **Xây dựng** (tuần 6–8): AWS CDK, phân quyền, luồng ảnh, lập trình API và unit test.
3. **Triển khai và kiểm thử** (tuần 9): deploy 2 stack, kiểm thử chức năng và phân quyền, CI/CD với GitHub Actions.
4. **Vận hành và kết thúc** (tuần 10): giám sát, theo dõi chi phí, dọn tài nguyên, viết báo cáo.

*Yêu cầu kỹ thuật*
- .NET 8 SDK, AWS CLI v2, AWS CDK v2, Node.js, Git.
- Tài khoản AWS có quyền tạo các dịch vụ trên; region `ap-southeast-1`.
- Hạ tầng chia 2 stack: `AuthenticationStack` (Cognito, SSM) và `BookInventoryServiceStack` (phần còn lại).

### 5. Lộ trình và mốc thời gian

| Mốc | Thời gian | Kết quả |
|---|---|---|
| Nền tảng AWS | 12/10 – 30/10/2026 | Tài khoản an toàn, nắm IAM, VPC, EC2, S3, Lambda, API Gateway |
| Phân tích và đề xuất | 02/11 – 13/11/2026 | Mô hình dữ liệu DynamoDB, proposal, sơ đồ kiến trúc |
| Xây dựng | 16/11 – 04/12/2026 | Mã CDK, 5 API, luồng ảnh, unit test đạt |
| Triển khai và kiểm thử | 07/12 – 11/12/2026 | Hệ thống chạy trên AWS, CI/CD |
| Kết thúc | 14/12 – 20/12/2026 | Báo cáo hoàn chỉnh, tài nguyên đã xoá |

### 6. Ước tính chi phí

Giả định lưu lượng thử nghiệm mỗi tháng: khoảng **100.000 request API** và **1.000 ảnh** tải lên, region `ap-southeast-1`.

| Dịch vụ | Ước tính (USD/tháng) |
|---|---|
| API Gateway (REST) | ~0,40 |
| Lambda | ~0,00 (trong Free Tier) |
| DynamoDB on-demand | ~0,05 |
| Rekognition (1.000 ảnh) | ~1,00 |
| Step Functions | ~0,10 |
| S3 | ~0,10 |
| CloudFront | ~0,00 (trong Free Tier) |
| Cognito | ~0,00 |
| Verified Permissions | ~0,10 |
| CloudWatch, X-Ray, SQS | ~0,20 |
| **Tổng** | **~2 USD/tháng** |

{{% notice note %}}
Đây là ước tính sơ bộ của nhóm. Giá thực tế phụ thuộc region và loại Free Tier của tài khoản; hãy kiểm tra lại bằng [AWS Pricing Calculator](https://calculator.aws/).
{{% /notice %}}

### 7. Đánh giá rủi ro

| Rủi ro | Ảnh hưởng | Khả năng | Biện pháp |
|---|---|---|---|
| Phát sinh chi phí ngoài dự kiến | Trung bình | Thấp | AWS Budgets cảnh báo 50/80/100%, xoá tài nguyên sau khi kiểm thử |
| Lộ access key | Cao | Thấp | Không commit key, dùng IAM user quyền vừa đủ, bật MFA |
| Cấu hình phân quyền sai | Cao | Trung bình | Chính sách Cedar tách riêng, kiểm thử 401/403 cho từng vai trò |
| Ảnh độc hại hoặc quá lớn | Trung bình | Trung bình | Rekognition kiểm duyệt, resize, presigned URL hết hạn sau 5 phút |
| Thiếu kinh nghiệm .NET/CDK | Trung bình | Trung bình | Học theo tuần, chia việc theo thành viên, review chéo |

### 8. Kết quả kỳ vọng

- Một microservice serverless chạy được trên AWS, triển khai và xoá bằng CDK.
- 5 API có xác thực và phân quyền theo vai trò; luồng ảnh bìa tự động kiểm duyệt.
- Bộ unit test và quy trình CI/CD mẫu.
- Tài liệu workshop song ngữ để người khác làm lại được (xem [mục 5](../5-workshop/)).
