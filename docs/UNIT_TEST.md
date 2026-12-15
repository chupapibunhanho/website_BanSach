# Unit test Customer và Security

Project `webstie_BanSach.Tests` dùng .NET Framework 4.8.1, xUnit 2.9.3, Moq 4.20.72, Microsoft.NET.Test.Sdk 17.14.1 và xunit.runner.visualstudio 3.1.5. Unit test không cần IIS, SMTP hoặc SQL Server. Moq thay thế IPermissionService và HTTP context khi kiểm tra bộ lọc MVC.

| Thư mục | Nhóm | Số ca |
|---|---|---:|
| Security | PermissionTests – vai trò, quyền, Guest Checkout, mặc định từ chối | 19 |
| Security | PasswordTests – chính sách, salt, xác minh hash | 17 |
| Business | CartTests – số lượng, tràn số, tồn kho | 9 |
| Business | CheckoutTests – dòng hàng, giới hạn tổng, phí cố định, ID trùng | 6 |
| Business | VoucherTests – mã, làm tròn, giới hạn giảm, quota và tái sử dụng | 17 |
| Business | CancellationTests – điều kiện CanCancel trên lịch sử đơn | 6 |
| Business | ReviewTests – số sao, tiêu đề, nhận xét | 7 |
| Business | AddressProfileTests – điện thoại, mã bưu chính, văn bản và chuẩn hóa tên | 9 |

## Chạy cục bộ hoặc trên CI Windows

Cần Visual Studio 2022 có công cụ ASP.NET, MSBuild, Test Platform, .NET Framework 4.8.1 Developer Pack và .NET SDK (đã dùng 9.0.320). Từ gốc repo trong Developer PowerShell, chạy khối sau trong bước CI riêng.

```powershell
msbuild .\webstie_BanSach\webstie_BanSach.sln /restore /p:RestorePackagesConfig=true /p:Configuration=Release /m
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$dir = (Resolve-Path .\webstie_BanSach.Tests\bin\Release\net481).Path
$dll = Join-Path $dir webstie_BanSach.Tests.dll
vstest.console.exe $dll "/TestAdapterPath:$dir" /ListTests
if ($LASTEXITCODE) { exit $LASTEXITCODE }
vstest.console.exe $dll "/TestAdapterPath:$dir" "/ResultsDirectory:$dir\TestResults" "/Logger:trx;LogFileName=unit.trx"
exit $LASTEXITCODE
```

Trong Visual Studio, mở solution, Build Solution rồi chọn Test → Test Explorer → Run All.

## Kết quả ngày 15/12/2026

Build Debug và Release thành công. VSTest 17.14.0 phát hiện 90 ca trên Release, 90 đạt, 0 lỗi, 0 bỏ qua. Chưa đo coverage. Không chạy integration test trong đợt này.

Các hàm internal được truy cập qua InternalsVisibleTo. Kiểm tra phí chỉ xác nhận mức phí cố định và subtotal riêng. Điều kiện hủy trên thẻ đơn không xác minh quyền sở hữu trong SQL. Cần integration test riêng cho quyền sở hữu, đơn hoàn tất đủ điều kiện đánh giá, số tiền lưu vào đơn, giao dịch đồng thời, trigger, cập nhật kho, redemption và ràng buộc duy nhất. RbacSmoke vẫn là công cụ riêng.
