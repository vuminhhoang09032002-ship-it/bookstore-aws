# Terminal 1: bật DynamoDB Local ở http://localhost:8000 (cần Java 17+).
# Để cửa sổ này mở trong suốt lúc test. Ctrl+C để tắt (dữ liệu sẽ mất vì chạy -inMemory).
param(
    [string]$DynamoDbLocalPath = "D:\Downloads\dynamodb-local"
)

if (-not (Test-Path "$DynamoDbLocalPath\DynamoDBLocal.jar")) {
    Write-Error "Không thấy $DynamoDbLocalPath\DynamoDBLocal.jar. Tải tại https://d1ni2b6xgvw0s0.cloudfront.net/v2.x/dynamodb_local_latest.zip rồi giải nén vào $DynamoDbLocalPath"
    exit 1
}

Set-Location $DynamoDbLocalPath
java "-Djava.library.path=./DynamoDBLocal_lib" -jar DynamoDBLocal.jar -sharedDb -inMemory -port 8000
