# Terminal 2: đặt biến môi trường, tạo bảng trong DynamoDB Local, rồi mở Lambda Test Tool ở http://localhost:5050.
# Chạy start-dynamodb.ps1 ở terminal khác trước.
$ErrorActionPreference = "Stop"

# Key giả: DynamoDB Local không kiểm tra key, và nhờ vậy không gọi nhầm lên AWS thật.
$Env:AWS_ACCESS_KEY_ID         = "local"
$Env:AWS_SECRET_ACCESS_KEY     = "local"
$Env:AWS_REGION                = "ap-southeast-1"
$Env:AWS_ENDPOINT_URL_DYNAMODB = "http://localhost:8000"
$Env:TABLE_NAME                = "BookInventory"
$Env:POWERTOOLS_TRACE_DISABLED = "true"
$Env:POWERTOOLS_SERVICE_NAME   = "BookInventory"

$endpoint = $Env:AWS_ENDPOINT_URL_DYNAMODB
$tables = aws dynamodb list-tables --endpoint-url $endpoint --query "TableNames" --output text
if ($LASTEXITCODE -ne 0) {
    Write-Error "Không kết nối được DynamoDB Local ở $endpoint. Đã chạy start-dynamodb.ps1 chưa?"
    exit 1
}

if (-not ($tables -match "\bBookInventory\b")) {
    Write-Host "Tạo bảng BookInventory..."
    aws dynamodb create-table --endpoint-url $endpoint --table-name BookInventory `
        --attribute-definitions AttributeName=BookId,AttributeType=S AttributeName=GSI1PK,AttributeType=S AttributeName=GSI1SK,AttributeType=S `
        --key-schema AttributeName=BookId,KeyType=HASH `
        --global-secondary-indexes "IndexName=GSI1,KeySchema=[{AttributeName=GSI1PK,KeyType=HASH},{AttributeName=GSI1SK,KeyType=RANGE}],Projection={ProjectionType=ALL}" `
        --billing-mode PAY_PER_REQUEST | Out-Null
} else {
    Write-Host "Bảng BookInventory đã có."
}

Set-Location "$PSScriptRoot\..\src\BookInventory\BookInventory.Api"
dotnet lambda-test-tool-8.0
