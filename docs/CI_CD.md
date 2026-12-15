# WebBanSach CI/CD

Workflow [ci-cd.yml](../.github/workflows/ci-cd.yml) gọi [pipeline.ps1](../.github/pipeline.ps1) bằng PowerShell trên [windows-2022](https://github.com/actions/runner-images/blob/main/images/windows/Windows2022-Readme.md). Quyền mặc định chỉ đọc contents. [Checkout](https://github.com/actions/checkout) dùng SHA của sự kiện, tắt lưu credential. Lần chạy mới thay lần cũ cùng sự kiện và ref.

| Sự kiện | CI | Delivery |
|---|---|---|
| Push lên main, trantung hoặc feature/** | Có | Khi CI thành công |
| Pull request vào main hoặc trantung | Có, trên commit merge thử | Không |
| workflow_dispatch | Có | Khi CI thành công |

## Hai job

1. **ci** tìm MSBuild, VSTest qua vswhere, kiểm tra targeting pack .NET Framework 4.8.1 và LINQ to SQL. NuGet tích hợp MSBuild restore cả packages.config và PackageReference. Build Release toàn solution MVC 5 và project test. ASP.NET Compiler kiểm tra Razor trong thư mục tạm với cấu hình kết nối rỗng.
2. VSTest liệt kê rồi chạy riêng assembly xUnit + Moq theo [UNIT_TEST.md](UNIT_TEST.md). CI thất bại khi lệnh lỗi, không có test hoặc số phát hiện, tổng và số đạt khác nhau. Summary lấy SHA, nhánh, trạng thái build và số liệu từ TRX. Bước upload chạy cả khi test lỗi và thu TRX nếu có.
3. **delivery** checkout lại cùng SHA trên runner riêng, restore rồi chạy MSBuild Web Publishing Pipeline với WebPublish/FileSystem. Lọc file chạy web, kiểm tra cấu hình Release và tài nguyên. Script bổ sung ảnh bìa `00000000000001.jpg` có trong Git nhưng thiếu trong csproj. Không lấy SQL, DBML, file cấu hình local, mã test, ký hiệu debug hoặc script gợi ý IDE. [Upload artifact](https://github.com/actions/upload-artifact) lưu thư mục website trong 10 ngày.

## Sử dụng

- Với PR, xem **Checks → ci → Details**, xử lý bước đỏ trước khi merge. Để chạy thủ công, khi workflow đã có trên nhánh mặc định, mở **Actions → WebBanSach CI/CD → Run workflow**, chọn ref rồi chạy.
- Xem **Summary** và log từng bước. Trong **Artifacts**, tải `unit-tests-<SHA>` để mở unit.trx bằng Visual Studio hoặc `WebBanSach-<SHA>` để nhận website. Cả hai giữ 10 ngày. Nếu thiếu TRX, xem log restore, build, discovery và VSTest. Nếu thiếu website, kiểm tra loại sự kiện, kết quả CI và bước Publish.
- Chạy local bằng PowerShell 7 trên Windows có Visual Studio 2022, Web Build Tools, Test Platform, .NET SDK và targeting pack 4.8.1. Từ gốc bản sao sạch, dùng thư mục tạm mới mỗi lần.

```powershell
$env:RUNNER_TEMP = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))).FullName
foreach ($task in 'Restore','Build','Test','Publish') {
    & pwsh -NoProfile -File .github/pipeline.ps1 $task
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
```

## Bàn giao

Continuous Delivery dừng ở gói website. Chưa bật Continuous Deployment. Trước khi triển khai IIS, nhóm cần cấp môi trường, cấu hình pool CLR v4, quyền thư mục, `ConnectionStrings.local.config` theo mẫu riêng và cấu hình SMTP an toàn bên ngoài artifact. Kiểm tra staging và chuẩn bị gói quay lui trước khi chuyển lưu lượng.

## Kiểm chứng local

Trên bản sao từ commit `d993db3`, actionlint 1.7.12 kiểm tra workflow thành công. Restore, build Release, biên dịch Razor và xuất TRX thành công. VSTest 17.14 phát hiện 109 ca, đạt 109, lỗi 0, bỏ qua 0. Đã thử tạo Summary từ TRX. Job delivery được mô phỏng bằng một bản sao riêng, WPP và bước kiểm tra gói trả về 455 file. Bộ lọc cấu hình kiểm tra các mẫu nhạy cảm phổ biến, không thay thế rà soát bảo mật khi thêm tài nguyên mới.

Chưa chạy trên GitHub, chưa kiểm chứng trigger, giao diện Summary, upload và tải artifact từ Actions. Chưa triển khai lên máy chủ hoặc kiểm thử tích hợp SQL/SMTP.
