# Unit test Web Bán Sách

Project `webstie_BanSach.Tests` tham chiếu trực tiếp website MVC 5 qua ProjectReference. Cả hai dùng .NET Framework 4.8.1. Solution dùng packages.config cho website và PackageReference cho test. xUnit 2.9.3 chạy qua xunit.runner.visualstudio 3.1.5 và Microsoft.NET.Test.Sdk 17.14.1. Moq 4.20.72 cung cấp HTTP context và IPermissionService khi test bộ lọc MVC.

## Phạm vi và kết quả local trên trantung

| Thư mục | Lớp | Nội dung | Đạt |
|---|---|---|---:|
| Security | PermissionTests | Guest, Customer, Admin, quyền lạ, mặc định từ chối, phản hồi 404 khi sai chủ | 22 |
| Security | PasswordTests | Chính sách mật khẩu, salt, hash sai định dạng | 18 |
| Business | AccountTests | Định dạng email qua AccountController.ValidEmail | 4 |
| Business | AddressProfileTests | Tên, điện thoại, mã bưu chính, địa chỉ dùng được | 13 |
| Business | CartTests | Số lượng cộng dồn, tồn kho, dữ liệu thêm, sửa, xóa không hợp lệ | 11 |
| Business | CheckoutTests | Tổng từng dòng, subtotal, mức phí cố định, mã T1 của Guest và Customer, đổi chủ và số lượng | 8 |
| Business | VoucherTests | Loại giảm, làm tròn, quota, đã sử dụng, mã không hoạt động | 17 |
| Business | CancellationTests | Điều kiện CanCancel theo trạng thái, COD, thanh toán và cờ tồn kho | 9 |
| Business | ReviewTests | Biên số sao, độ dài tiêu đề và nhận xét | 7 |

Restore và build Debug, Release thành công. VSTest 17.14 phát hiện 109 ca Release, đạt 109, lỗi 0, bỏ qua 0. Một assembly thử riêng ngoài repo có một test cố ý thất bại đã trả exit code 1. Chưa chạy trên GitHub Runner hoặc kiểm tra giao diện Test Explorer.

## Cách chạy

Trong Visual Studio 2022, mở `webstie_BanSach/webstie_BanSach.sln`, chọn Build Solution, sau đó Test → Test Explorer. Chọn Run All hoặc lọc theo lớp và chọn Run cho nhóm hoặc từng ca.

Trên Windows có VS 2022 với Web Build Tools, Test Platform, targeting pack 4.8.1 và .NET SDK, chạy PowerShell từ gốc repo. Bản build đầu tiên cần nguồn NuGet hoặc cache. Các lệnh dưới đây dùng được cho CI Windows. Có thể chỉ giữ Release trong vòng lặp build.

```powershell
$ErrorActionPreference='Stop'
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
$vstest = Join-Path $vs 'Common7\IDE\Extensions\TestPlatform\vstest.console.exe'
$sln = '.\webstie_BanSach\webstie_BanSach.sln'
& $msbuild $sln /t:Restore /p:RestorePackagesConfig=true /p:Configuration=Release /v:minimal /nologo
if ($LASTEXITCODE) { exit $LASTEXITCODE }
foreach ($config in 'Debug','Release') {
    & $msbuild $sln /t:Build /p:Configuration=$config /m /v:minimal /nologo
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
$dir = (Resolve-Path '.\webstie_BanSach.Tests\bin\Release\net481').Path
$dll = Join-Path $dir 'webstie_BanSach.Tests.dll'
$outDir = Join-Path $dir 'TestResults'
$list = & $vstest $dll "/TestAdapterPath:$dir" /ListTests
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$count = @($list | Where-Object { $_ -match '^\s*webstie_BanSach\.Tests\.' }).Count
Write-Host "Discovered $count"
if (!$count) { throw 'No tests discovered' }
& $vstest $dll "/TestAdapterPath:$dir" "/ResultsDirectory:$outDir" "/Logger:trx;LogFileName=unit.trx" '/Logger:console;verbosity=quiet'
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$trx = [xml](Get-Content (Join-Path $outDir 'unit.trx') -Raw)
$c = $trx.TestRun.ResultSummary.Counters
if ([int]$c.total -ne $count -or [int]$c.passed -ne $count) { throw 'Missing, failed or skipped tests' }
```

TRX nằm tại `webstie_BanSach.Tests/bin/Release/net481/TestResults/unit.trx`. CI nên thu tệp này kể cả khi VSTest trả lỗi. Để chạy riêng nhóm sau build, dùng `& $vstest $dll "/TestAdapterPath:$dir" "/TestCaseFilter:FullyQualifiedName~CheckoutTests"` thay cho khối discovery và chạy toàn bộ.

## Giới hạn

Unit test chạy độc lập với SQL Server, IIS, SMTP và Internet. T1 kiểm tra tính khớp giữa mã, người dùng và dòng hàng. Quyền sở hữu trong SQL, địa chỉ mặc định, sách còn bán, ghi giỏ, grand total lưu trong SQL, giao dịch thanh toán, điều kiện mua hàng và đánh giá trùng cần kiểm thử tích hợp riêng. Tương tự với trigger, ràng buộc duy nhất, hoàn lượt voucher, cập nhật kho, tranh chấp đồng thời và rollback. Không chạy integration test trong đợt này.
