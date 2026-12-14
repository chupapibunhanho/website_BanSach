# RBAC của Bookstore

Ngày kiểm tra 14/12/2026 · ASP.NET MVC 5 · .NET Framework 4.8.1 · SQL Server · LINQ to SQL

## Luồng xử lý

Trước đây AdminAccess kiểm tra ADMIN, các controller Customer tự kiểm tra role ở nhiều chỗ. Một số POST và AJAX trả redirect khi chưa đăng nhập. Nay route mặc định đi qua các bước sau.

1. CustomerAuthenticationFilter giải mã Forms cookie, kiểm tra hạn vé và nonce của AuthSessions. Truy vấn xác thực hiện có đối chiếu UserId, IsActive, role và dấu kiểm mật khẩu với phiên máy chủ. Nếu truy vấn thành công nhưng tài khoản không còn khớp, nonce bị loại bỏ. Không dùng Session["AdminId"] để cấp quyền.
2. CustomerPrincipal cung cấp UserId, RoleName và DisplayName. PermissionFilter toàn cục đọc thuộc tính của chính method mà MVC đã chọn, chạy trước bộ lọc anti-forgery của action. PermissionService chỉ chấp nhận CustomerPrincipal đã xác thực, ID dương. RolePermissions tra tập quyền trong bộ nhớ, không truy vấn thêm. Role so sánh không phân biệt hoa thường, permission phân biệt hoa thường.
3. Thiếu khai báo, tập quyền rỗng, role hoặc permission lạ đều không được cấp quyền. Nhiều quyền trên một action phải thỏa tất cả. AllowAnonymous công khai, GuestOnly chỉ dành cho người chưa đăng nhập. AllowGuest chỉ mở ngoại lệ cho checkout.customer đơn lẻ ngoài Admin. Guest không có hàng trong Roles. Vé không hợp lệ dẫn tới danh tính ẩn danh.
4. AdminAccess vẫn kiểm tra ADMIN, ghi AdminId và AdminName từ principal và xác thực token mọi POST. POST ngoài nhóm Get* mở TransactionScope. Chỉ JSON ErrCode bằng 1 mới ghi AuditLog rồi Complete. Các nhánh lỗi không Complete. Hệ thống tệp của Upload nằm ngoài giao dịch SQL. ManagementBase trong Business/Management.cs truyền AdminAccess cho 5 controller trong ManagementController.cs.
5. Service kiểm tra tài nguyên thuộc người dùng và trạng thái nghiệp vụ. Razor dùng cùng PermissionService cho menu và nút. Guest vẫn có lối vào đăng nhập từ giỏ và yêu thích.

## Ma trận vai trò và quyền

| Quyền hoặc chính sách | Guest | CUSTOMER | ADMIN |
|---|---|---|---|
| AllowAnonymous | Có | Có | Có |
| GuestOnly | Có | — | — |
| `cart.manage_own` | — | Có | — |
| `wishlist.manage_own` | — | Có | — |
| `checkout.customer` | — | Có | — |
| `profile.read_own` | — | Có | — |
| `profile.update_own` | — | Có | — |
| `password.change_own` | — | Có | — |
| `addresses.manage_own` | — | Có | — |
| `vouchers.read_own` | — | Có | — |
| `vouchers.use_own` | — | Có | — |
| `orders.read_own` | — | Có | — |
| `orders.cancel_own` | — | Có | — |
| `orders.reorder_own` | — | Có | — |
| `reviews.create_own` | — | Có | — |
| `dashboard.view` | — | — | Có |
| `books.manage` | — | — | Có |
| `categories.manage` | — | — | Có |
| `authors.manage` | — | — | Có |
| `publishers.manage` | — | — | Có |
| `customers.manage` | — | — | Có |
| `orders.manage` | — | — | Có |
| `coupons.manage` | — | — | Có |
| `payment_methods.manage` | — | — | Có |
| `reviews.manage` | — | — | Có |
| `revenue.view` | — | — | Có |

Guest có thể dùng bốn action dùng chung của Checkout theo ngoại lệ bên dưới. Không gán quyền Customer cho Guest. ADMIN không kế thừa CUSTOMER.

## Ma trận action

136 phương thức trên 21 controller, gồm 59 phương thức quản trị. Cột POST gồm 64 phương thức, tất cả cần anti-forgery qua ValidateAntiForgeryToken hoặc AdminAccess. Các action trùng tên nhưng khác HTTP verb được liệt kê riêng theo cột.

| Controller | GET | POST | Chính sách hoặc quyền |
|---|---|---|---|
| Account | Login, Register, VerifyRegistration, RegistrationSuccess, ForgotPassword, VerifyPasswordReset, ResetPassword, PasswordResetSuccess, ChangePasswordSuccess | Login, LoginStatus, Register, ResendRegistrationCode, EditRegistration, VerifyRegistration, ForwardForgotPassword, ForgotPassword, VerifyPasswordReset, ResendPasswordReset, ChangeResetEmail, ResetPassword, Logout | AllowAnonymous |
| Account | Profile | — | profile.read_own |
| Account | — | UpdateProfile | profile.update_own |
| Account | AddressList, CreateAddress, EditAddress | SaveAddress, SetDefaultAddress, DeleteAddress | addresses.manage_own |
| Account | ChangePassword | ChangePassword | password.change_own |
| AccountManagement | Login | — | AllowAnonymous |
| AuthorMgmt | AuthorList, AddAuthor, UpdateAuthor, GetAuthorInfo | GetAuthorList, Insert, Update, Delete | authors.manage |
| Book | Index, Search, Details, Reviews, Recent, QuickView | — | AllowAnonymous |
| BookMgmt | BookList, AddBook, UpdateBook, GetDropdownData, GetBookInfo | GetBookList, Insert, Update, Delete, Upload | books.manage |
| Cart | Index, Summary, Items | Add, Update, Remove, ValidateSelection | cart.manage_own |
| Cart | — | Voucher | cart.manage_own + vouchers.read_own + vouchers.use_own |
| CategoryMgmt | CategoryList, AddCategory, UpdateCategory, GetCategoryInfo | GetCategoryList, Insert, Update, Delete | categories.manage |
| Checkout | — | BeginLogin, CheckEmail, SendCode, VerifyCode, InvalidateEmail | GuestOnly |
| Checkout | Index, Success | BuyNow, Place | Guest hoặc checkout.customer |
| Checkout | — | FromCart | checkout.customer + cart.manage_own |
| Checkout | — | Voucher | checkout.customer + vouchers.read_own + vouchers.use_own |
| Checkout | — | AddAddressFromCheckout | checkout.customer + addresses.manage_own |
| Dashboard | Dashboard | GetDashboard | dashboard.view |
| Home | BestSellersPartial, NewestPartial, CategoriesPartial, Index, About, Contact | — | AllowAnonymous |
| CustomerMgmt | CustomerList, CustomerDetail, UpdateCustomer | Update, Delete | customers.manage |
| CouponMgmt | CouponList, AddCoupon, UpdateCoupon | Save | coupons.manage |
| PaymentMethodMgmt | PaymentMethodList, AddPaymentMethod, UpdatePaymentMethod | Save | payment_methods.manage |
| ReviewMgmt | ReviewList | Save | reviews.manage |
| Revenue | Revenue | — | revenue.view |
| OrderHistory | Index, Details | — | orders.read_own |
| OrderHistory | — | Reorder | orders.reorder_own + cart.manage_own |
| OrderHistory | — | Cancel | orders.cancel_own |
| OrderMgmt | OrderList, OrderDetail, UpdateOrder, GetOrderInfo, GetPaymentMethods | GetOrderList, Update | orders.manage |
| PublisherMgmt | PublisherList, AddPublisher, UpdatePublisher, GetPublisherInfo | GetPublisherList, Insert, Update, Delete | publishers.manage |
| Review | Write | Write | reviews.create_own |
| Voucher | Index | — | vouchers.read_own |
| Wishlist | Index, Status | Set, Remove | wishlist.manage_own |
| Wishlist | — | AddSelectedToCart | wishlist.manage_own + cart.manage_own |

- GET đọc hoặc dựng trang. Các trang xác thực vẫn kiểm tra TempData, trạng thái OTP và thời hạn. ChangePasswordSuccess cần truy cập được sau khi thu hồi cookie. Logout dọn phiên qua POST có token, kể cả khi vé đã hết hạn.
- Các POST Get* quản trị, LoginStatus và ValidateSelection đọc hoặc kiểm tra dữ liệu. Insert, Update, Delete, Save và Upload quản trị thay đổi dữ liệu hoặc tệp. Các POST xác thực có thể tạo phiên, gửi OTP, tạo tài khoản hoặc đổi mật khẩu.
- Cart.Add/Update/Remove, Wishlist.Set/Remove/AddSelectedToCart, cập nhật hồ sơ, địa chỉ, mật khẩu, Review.Write, Reorder, Cancel và Place có thể ghi dữ liệu. Voucher quản lý lựa chọn theo phiên, chỉ ghi redemption khi đặt đơn. BuyNow, FromCart và các bước xác minh quản lý phiên, có thể gửi email.
- Khi mang voucher từ giỏ sang thanh toán, kiểm tra lại quyền sử dụng và chủ phiên. Place kiểm tra thêm vouchers.use_own nếu có mã và addresses.manage_own nếu chọn địa chỉ. Guest không chọn được địa chỉ đã lưu. Guest Checkout giữ sản phẩm qua CheckoutHandoff dùng một lần, gắn ID sau đăng nhập, làm mới giá, token và xác minh.

## Quyền sở hữu và phản hồi

| Tài nguyên | Điều kiện |
|---|---|
| Hồ sơ và mật khẩu | ID từ principal, tài khoản hoạt động và đúng role. Đặt lại mật khẩu dùng trạng thái OTP máy chủ. |
| Địa chỉ | UserId + AddressId + chưa xóa. Kiểm tra phiên bản khi sửa và khi dùng địa chỉ đã lưu. |
| Giỏ | CartItemId nối ShoppingCarts.UserId. Kiểm tra đủ tập ID trước khi xóa hoặc tính giá. |
| Wishlist | Favorites theo UserId + BookId. BookId công khai có thể xuất hiện trong nhiều wishlist. |
| Đơn | Lọc UserId trước khi đọc chi tiết, mua lại hoặc khóa đơn để hủy. Chỉ mua lại sách thuộc đơn đủ điều kiện. Giữ điều kiện thanh toán, trạng thái, vận chuyển và sổ kho. |
| Voucher | Mã công khai vẫn theo chính sách gốc. Lịch sử đối chiếu cả UserId của redemption và đơn. Lựa chọn giỏ và checkout gắn chủ phiên. |
| Đánh giá | Kiểm tra BookId, UserId, đơn hoàn thành và đánh giá đã tồn tại. |
| Checkout | Flow phải khớp UserId kể cả null cho Guest, còn hạn, đúng token khi cập nhật. GET Success đọc flow trong phiên. |

GET trang riêng khi chưa đăng nhập trả 302 tới Account/Login kèm returnUrl nội bộ. AJAX, POST và GET JSON riêng của Cart/Wishlist trả 401, chặn Forms Authentication đổi thành redirect. Sai quyền khi đã xác thực trả 403. Token anti-forgery sai trả 400 khi đã qua bước quyền. Không tìm thấy tài nguyên riêng hoặc sai chủ trả 404, AJAX nhận thông báo chung khi service phát sinh OwnedResourceNotFoundException. Dữ liệu nhập sai, phiên hết hạn, OTP, trạng thái đơn và giới hạn voucher giữ hợp đồng riêng. Không dựa vào ID người dùng, role hay quyền từ request.

## Kiểm thử và giới hạn

**Pass** chỉ áp dụng cho tầng được nêu. **Fail** ghi nhận cả lỗi gián đoạn dù lần khác thành công. **Not Tested** là chưa chạy ca đó đầy đủ. Không có thông tin đăng nhập thử nghiệm được cung cấp. Không thay đổi tài khoản, không tạo đơn, không gửi OTP, không phát sinh giao dịch nghiệp vụ. Dùng IIS Express localhost cổng 18973, service đọc trực tiếp và tiến trình kiểm tra MVC tách biệt.

| # | Ca | Kết quả | Bằng chứng và phạm vi |
|---|---|---|---|
| 1 | Guest trang chủ | Fail | Trước sửa 200, sau sửa có cả 200 và 500 do timeout. Lần cuối / và /Home/Index cùng trả 200. |
| 2 | Guest danh mục | Fail | /Book có 200 và 500. Ba lần sau liên tiếp 200. |
| 3 | Tìm kiếm | Pass | GET /Book/Search?q=an trả 200. |
| 4 | Chi tiết | Pass | Details, Reviews và QuickView của sách 200 đều HTTP 200. |
| 5 | Mua ngay | Pass | POST BuyNow, token hợp lệ, số lượng 1, trả 200. |
| 6 | Guest Checkout | Pass | Form, token, CheckEmail, BeginLogin 302, cùng flow khi quay lại trước login. Chưa gửi hoặc xác nhận OTP, đăng nhập thành công hay đặt đơn. |
| 7 | Guest giỏ | Pass | 302, Summary AJAX 401, Update 401. |
| 8 | Guest yêu thích | Pass | 302, Status AJAX 401. |
| 9 | Guest quản trị | Pass | Dashboard và CustomerList 302, Revenue AJAX và GetBookList POST 401. |
| 10 | Hồ sơ Customer | Pass | Filter giả lập và ProfileService.Get đọc SQL. |
| 11 | Giỏ Customer | Pass | Filter và CartService.Get, giỏ trống. |
| 12 | Wishlist Customer | Pass | Filter và WishlistService.Get. Owned loại sách chỉ thuộc người khác. |
| 13 | Dùng voucher | Not Tested | Đọc danh sách và tính thử với VoucherService.Validate thành công. Chưa áp dụng qua giao diện hoặc ghi redemption. |
| 14 | Đơn chính chủ | Pass | Service ban đầu lỗi SQL 208. Sau sửa có lần timeout, lần kiểm tra lại đọc được danh sách và chi tiết, CanCancel false khi không có bằng chứng. |
| 15 | Đơn khác chủ | Pass | OrderDetailService.Get trả null với ID của khách khác. Kiểm tra filter lỗi ownership AJAX 404 riêng. |
| 16 | Hủy đơn khác chủ | Not Tested | Đã rà SQL khóa theo OrderId và UserId, không gọi lệnh hủy. |
| 17 | Sửa địa chỉ khác chủ | Not Tested | AddressService.Get xác nhận không thấy địa chỉ khác chủ, chưa POST sửa. |
| 18 | Sửa giỏ khác chủ | Not Tested | Không có CartItem cho ca chéo. |
| 19 | Customer vào Admin | Pass | Filter trả 403 trên 59 method Admin với principal mô phỏng. |
| 20 | Admin Dashboard | Pass | Filter và Dashboard_ctrl.GetDashboard trả ErrCode 1 ở tầng nghiệp vụ. |
| 21 | Admin nghiệp vụ được cấp | Pass | Filter và BookMgmt_ctrl.GetPagedList trả ErrCode 1. Chỉ đọc. |
| 22 | Admin vào Customer | Pass | Filter mô phỏng 403 trên các action dành riêng cho Customer và checkout. |
| 23 | Role lạ | Pass | Filter từ chối mọi method bảo vệ, kể cả GuestOnly. |
| 24 | Permission lạ | Pass | Unknown và Missing đều 403 cho cả hai role trong kiểm tra riêng. |
| 25 | Vô hiệu hóa | Not Tested | Không đổi IsActive. |
| 26 | Phiên hết hạn | Not Tested | Nonce không có trong cache bị từ chối. Chưa chờ vé hết hạn. |
| 27 | Cookie sai | Pass | .ASPXAUTH không hợp lệ, Cart AJAX 401, GET thường 302. |
| 28 | Thiếu anti-forgery | Pass | POST Login và BuyNow trả 400. Chưa thử với phiên Admin hợp lệ. |
| 29 | Đổi role sau login | Not Tested | Chưa đổi role thật. Có đối chiếu role với AuthSessions mỗi request có vé và nonce hợp lệ. |
| 30 | Audit và giao dịch | Not Tested | Đã thử TransactionScope rỗng với ErrCode 0 và xác nhận Aborted. Chưa kiểm tra ghi log, commit hoặc rollback có dữ liệu SQL. |

### Regression và hạ tầng

- MSBuild Debug và Release kèm MvcBuildViews=true đều thành công trên source cuối. Đường dẫn tạm trong sandbox gây lỗi độ dài khi biên dịch Razor, đã chạy lại ngoài sandbox. Kiểm tra HTTP thêm cho đăng ký, quên mật khẩu, chuyển hướng trang cá nhân và AJAX không bị Forms đổi thành HTML.
- **Fail về độ ổn định SQL**. AUTO_CLOSE đọc được bằng 0. Có timeout lúc kết nối sau login, timeout thực thi SQL và HTTP 500. Ảnh chụp DMV cho thấy process_physical_memory_low bật, khoảng 713 MiB RAM khả dụng, một SELECT chờ SLEEP_BUFFERPOOL_HELPLW và không bị phiên khác khóa tại thời điểm đó. Chưa xác định nguyên nhân gốc.
- Metadata của kết nối không thấy dbo.StockMovement, dbo.AuditLog, dbo.OrderDecision, dbo.RefundRequest và cột dbo.CouponRedemptions.ReleasedAt. Truy vấn StockMovement gặp SQL 208. Riêng màn hình lịch sử và chi tiết Customer khi gặp 208 từ truy vấn này sẽ ghi cảnh báo, coi như chưa có bằng chứng ghi kho và ẩn hủy. Các lỗi khác vẫn đi theo xử lý lỗi cũ. Không thay đổi OrderLedger, không giả lập trừ kho, không bỏ qua audit. Cần đối chiếu schema và quyền môi trường trước khi kiểm thử đặt đơn, hủy, hoàn và ghi Admin. Nếu thiếu bảng audit, INSERT không thành công và giao dịch không được Complete.
- Chưa chạy end-to-end với cookie hợp lệ của Customer hoặc Admin, chưa thử POST liên tài khoản, chưa kiểm thử trực quan các menu sau đăng nhập. Test filter không chứng minh việc lưu dữ liệu hay phát hành cookie.

### Chạy lại kiểm tra độc lập

Dùng Windows PowerShell sau khi build, từ thư mục gốc. Tiến trình chỉ chạy filter với principal mô phỏng, kiểm tra khai báo HTTP verb, anti-forgery, nhánh 404 và rollback scope rỗng. Không cấp cookie cho website.

```powershell
$stage = Join-Path $env:TEMP ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item webstie_BanSach\bin\*.dll -Destination $stage
Copy-Item tools\RbacSmoke.cs -Destination $stage
Push-Location $stage
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.Web.dll,System.Transactions.dll,System.Web.Mvc.dll,webstie_BanSach.dll RbacSmoke.cs
    if ($LASTEXITCODE -eq 0) { .\RbacSmoke.exe }
} finally { Pop-Location }
```

## Mở rộng và sơ đồ

1. Thêm hằng quyền vào Permissions.cs và gán đúng tập trong RolePermissions. Không phân quyền theo chuỗi do client gửi.
2. Gắn RequirePermission cho từng overload, khai báo HTTP verb. Ghi dữ liệu bằng POST có anti-forgery, với Admin phải có AdminAccess trực tiếp hoặc kế thừa. Kiểm tra ownership trong truy vấn trước khi thao tác và trong giao dịch nếu có.
3. Đồng bộ view, cập nhật ma trận và test âm cho Guest, sai vai trò, thiếu quyền và sai chủ. IPermissionService có thể mock bằng Moq khi test PermissionFilter. RolePermissions và PermissionService kiểm thử độc lập với SQL.
4. Sequence Diagram cần cập nhật gồm đăng nhập và thu hồi phiên, Guest Checkout qua đăng nhập, giỏ và wishlist, áp mã, hồ sơ và địa chỉ, đọc/hủy/mua lại đơn, đánh giá, quản trị với audit và rollback, từ chối AJAX và anti-forgery.
5. Class Diagram cần cập nhật BookStore_ClassDiagram.puml với CustomerPrincipal, AuthSessions, CustomerAuthenticationFilter, Permissions, RolePermissions, IPermissionService, PermissionService, RequirePermissionAttribute, GuestOnlyAttribute, PermissionFilter, AdminAccess, ManagementBase và quan hệ giữa controller, service, OwnedResourceNotFoundException. Không thêm bảng RBAC.

## Tệp bàn giao

Thêm mới trong webstie_BanSach gồm `Security/Rbac/Permissions.cs`, `Security/Rbac/PermissionService.cs` (bao gồm RolePermissions), `Security/Rbac/RequirePermissionAttribute.cs` (bao gồm PermissionFilter và GuestOnlyAttribute), `Services/OwnedResourceNotFoundException.cs`. Ngoài dự án có `tools/RbacSmoke.cs` và `docs/RBAC.md`.

| Thư mục | Tệp đã sửa |
|---|---|
| webstie_BanSach/App_Start | `FilterConfig.cs` |
| webstie_BanSach/Controllers | `AccountController.cs`, `AdminAccess.cs`, `AuthorMgmtController.cs`, `BookController.cs`, `BookMgmtController.cs`, `CartController.cs`, `CategoryMgmtController.cs`, `CheckoutController.cs`, `DashboardController.cs`, `HomeController.cs`, `ManagementController.cs`, `OrderHistoryController.cs`, `OrderMgmtController.cs`, `PublisherMgmtController.cs`, `ReviewController.cs`, `VoucherController.cs`, `WishlistController.cs` |
| webstie_BanSach/Security | `CustomerAuthentication.cs` |
| webstie_BanSach/Services | `AddressService.cs`, `CartService.cs`, `CheckoutOrderService.cs`, `CheckoutQuoteService.cs`, `OrderCancellationService.cs`, `OrderDetailService.cs`, `OrderHistoryService.cs`, `VoucherService.cs`, `WishlistService.cs` |
| webstie_BanSach/Views/Book | `Details.cshtml`, `_QuickView.cshtml` |
| webstie_BanSach/Views/OrderHistory | `Details.cshtml`, `Index.cshtml` |
| webstie_BanSach/Views/Shared | `_AccountSidebar.cshtml`, `_AdminLayout.cshtml`, `_BookCard.cshtml`, `_CustomerHeader.cshtml`, `_Layout.cshtml` |
| webstie_BanSach | `webstie_BanSach.csproj` |
