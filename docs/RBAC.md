# RBAC của Bookstore

Tích hợp từ 1592583 · ASP.NET MVC 5 · .NET Framework 4.8.1 · SQL Server · LINQ to SQL

## Luồng xử lý

Trước đây AdminAccess kiểm tra ADMIN, các controller Customer tự kiểm tra role ở nhiều chỗ. Một số POST và AJAX trả redirect khi chưa đăng nhập. Nay route mặc định đi qua các bước sau.

1. CustomerAuthenticationFilter giải mã Forms cookie, kiểm tra hạn vé và nonce của AuthSessions. Truy vấn xác thực hiện có đối chiếu UserId, IsActive, role và dấu kiểm mật khẩu với phiên máy chủ. Nếu truy vấn thành công nhưng tài khoản không còn khớp, nonce bị loại bỏ. Không dùng Session["AdminId"] để cấp quyền.
2. CustomerPrincipal cung cấp UserId, RoleName và DisplayName. PermissionFilter toàn cục đọc thuộc tính của chính method mà MVC đã chọn, chạy trước bộ lọc anti-forgery của action. PermissionService chỉ chấp nhận CustomerPrincipal đã xác thực, ID dương. RolePermissions tra tập quyền trong bộ nhớ, không truy vấn thêm. Role so sánh không phân biệt hoa thường, permission phân biệt hoa thường.
3. Thiếu khai báo, tập quyền rỗng, role hoặc permission lạ đều không được cấp quyền. Nhiều quyền trên một action phải thỏa tất cả. AllowAnonymous công khai, GuestOnly chỉ dành cho người chưa đăng nhập. AllowGuest chỉ mở ngoại lệ cho checkout.customer đơn lẻ ngoài Admin. Guest không có hàng trong Roles. Vé không hợp lệ dẫn tới danh tính ẩn danh.
4. AdminAccess vẫn kiểm tra ADMIN, ghi AdminId và AdminName từ principal và xác thực token mọi POST. POST ngoài nhóm Get* mở TransactionScope. Chỉ JSON ErrCode bằng 1 mới ghi AuditLog rồi Complete. Các nhánh lỗi không Complete. Hệ thống tệp của Upload nằm ngoài giao dịch SQL. ManagementBase ở Controllers/ManagementBase.cs áp dụng AdminAccess cho 5 controller quản lý.
5. Service kiểm tra tài nguyên thuộc người dùng và trạng thái nghiệp vụ. OwnedResourceNotFoundException thuộc Business/Customer.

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

145 phương thức trên 21 controller, gồm 67 phương thức quản trị. Cột POST gồm 64 phương thức, tất cả cần anti-forgery qua ValidateAntiForgeryToken hoặc AdminAccess. Các action trùng tên nhưng khác HTTP verb được liệt kê riêng theo cột.

| Controller | GET | POST | Chính sách hoặc quyền |
|---|---|---|---|
| Account | Login, Register, VerifyRegistration, RegistrationSuccess, ForgotPassword, VerifyPasswordReset, ResetPassword, PasswordResetSuccess, ChangePasswordSuccess | Login, LoginStatus, Register, ResendRegistrationCode, EditRegistration, VerifyRegistration, ForwardForgotPassword, ForgotPassword, VerifyPasswordReset, ResendPasswordReset, ChangeResetEmail, ResetPassword, Logout | AllowAnonymous |
| Account | Profile | — | profile.read_own |
| Account | — | UpdateProfile | profile.update_own |
| Account | AddressList, CreateAddress, EditAddress | SaveAddress, SetDefaultAddress, DeleteAddress | addresses.manage_own |
| Account | ChangePassword | ChangePassword | password.change_own |
| AccountManagement | Login | — | AllowAnonymous |
| AuthorMgmt | AuthorList, AddAuthor, UpdateAuthor, GetAuthorInfo | GetAuthorList, Insert, Update, Delete | authors.manage |
| Book | Index, Search, Details, Reviews, Recent, QuickView, StockLevels | — | AllowAnonymous |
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
| CustomerMgmt | GetList, GetProfile, CustomerList, CustomerDetail, UpdateCustomer | Update, Delete | customers.manage |
| CouponMgmt | GetList, GetInfo, CouponList, AddCoupon, UpdateCoupon | Save | coupons.manage |
| PaymentMethodMgmt | GetList, GetInfo, PaymentMethodList, AddPaymentMethod, UpdatePaymentMethod | Save | payment_methods.manage |
| ReviewMgmt | GetList, ReviewList | Save | reviews.manage |
| Revenue | GetList, Revenue | — | revenue.view |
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
| Đơn | Lọc UserId trước khi đọc chi tiết, mua lại hoặc khóa đơn để hủy. Chỉ mua lại sách thuộc đơn đủ điều kiện. Giữ điều kiện thanh toán, trạng thái, vận chuyển và kiểm tra tồn kho hiện tại. |
| Voucher | Mã công khai vẫn theo chính sách gốc. Lịch sử đối chiếu cả UserId của redemption và đơn. Lựa chọn giỏ và checkout gắn chủ phiên. |
| Đánh giá | Kiểm tra BookId, UserId, đơn hoàn thành và đánh giá đã tồn tại. |
| Checkout | Flow phải khớp UserId kể cả null cho Guest, còn hạn, đúng token khi cập nhật. GET Success đọc flow trong phiên. |

GET trang riêng khi chưa đăng nhập trả 302 tới Account/Login kèm returnUrl nội bộ. AJAX, POST và GET JSON riêng của Cart/Wishlist trả 401, chặn Forms Authentication đổi thành redirect. Sai quyền khi đã xác thực trả 403. Token anti-forgery sai trả 400 khi đã qua bước quyền. Không tìm thấy tài nguyên riêng hoặc sai chủ trả 404, AJAX nhận thông báo chung khi service phát sinh OwnedResourceNotFoundException. Dữ liệu nhập sai, phiên hết hạn, OTP, trạng thái đơn và giới hạn voucher giữ hợp đồng riêng. Không dựa vào ID người dùng, role hay quyền từ request.

## Kiểm thử độc lập

RbacSmoke kiểm tra bộ lọc trên 145 phương thức với Guest, CUSTOMER, ADMIN và vai trò không hợp lệ. Kiểm tra 404 mô phỏng ngoại lệ sai chủ. Kiểm thử này không chạy toàn bộ pipeline HTTP hoặc kết nối SQL.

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
