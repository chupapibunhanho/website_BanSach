using System;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Models;
using webstie_BanSach.Security;
using webstie_BanSach.Services;
using webstie_BanSach.Security.Rbac;

namespace webstie_BanSach.Controllers
{
    public sealed class CheckoutFlow
    {
        public string Token, OrderCode, Email, Name, Phone, City, Ward, Address;
        public long? UserId;
        public DateTime ExpiresUtc;
        public DateTime OrderCreatedAtUtc;
        public CheckoutQuote Quote;
        public CheckoutEmailVerification Verification;
        public long? OrderId;
        public long EmailRevision;
        public string SelectedEmail;
        public System.Collections.Generic.IList<webstie_BanSach.ViewModels.AddressItem> Addresses;
        public long? SelectedAddressId;
        public string SelectedAddressVersion;
        public string VoucherCode, OrderVoucherCode;
        public decimal VoucherDiscount, OrderSubtotal, OrderDiscount, OrderShipping;
    }
    public sealed class CheckoutController : Controller
    {
        private readonly CheckoutQuoteService quotes = new CheckoutQuoteService();
        private long? CustomerId => (User as CustomerPrincipal)?.UserId;
        private CheckoutFlow Flow {
            get {
                var f = Session["checkout-flow"] as CheckoutFlow;
                if (f == null && CustomerId.HasValue) {
                    f = CheckoutHandoff.Consume(HttpContext, CustomerId.Value);
                    if (f != null && !f.UserId.HasValue && f.Quote != null && f.Quote.Lines.Count == 1 && !f.Quote.Lines[0].CartItemId.HasValue) {
                        try {
                            var original = f.Quote.Lines[0];
                            var fresh = quotes.BuyNow(original.BookId, original.Quantity);
                            if (fresh.Lines[0].UnitPrice != original.UnitPrice) TempData["CheckoutNotice"] = "Giá sách đã thay đổi. Vui lòng kiểm tra lại trước khi đặt hàng.";
                            f.Quote = fresh; f.UserId = CustomerId; f.Token = RegistrationOtp.Token();
                            f.Verification = new CheckoutEmailVerification(f.Token);
                            PopulateCustomer(f);
                            Session["checkout-flow"] = f;
                        } catch (InvalidOperationException) { TempData["CheckoutError"] = "Sách không còn bán, không đủ tồn kho hoặc tài khoản không còn hợp lệ. Vui lòng chọn lại sản phẩm."; f = null; }
                    } else f = null;
                }
                return f != null && f.ExpiresUtc > DateTime.UtcNow && f.UserId == CustomerId ? f : null;
            }
        }
        private CheckoutFlow Create(CheckoutQuote quote) {
            var token = RegistrationOtp.Token();
            var f = new CheckoutFlow { Token = token, OrderCode = Guid.NewGuid().ToString("N"), UserId = CustomerId,
                ExpiresUtc = DateTime.UtcNow.AddMinutes(30), Quote = quote, Verification = new CheckoutEmailVerification(token) };
            if (f.UserId.HasValue) PopulateCustomer(f);
            Session["checkout-flow"] = f; return f;
        }
        private static void PopulateCustomer(CheckoutFlow f) {
            using (var db = new DatabaseDataContext()) {
                var u = db.Users.Where(x => x.UserId == f.UserId.Value && x.IsActive).Select(x => new { x.FullName, x.Email }).SingleOrDefault();
                if (u == null) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                f.Name = u.FullName; f.Email = u.Email;
            }
            f.Addresses = new AddressService().List(f.UserId.Value);
            var a = f.Addresses.FirstOrDefault(x => x.IsDefault && AddressService.Usable(x));
            if (a != null) SelectAddress(f,a);
        }
        private static void SelectAddress(CheckoutFlow f, webstie_BanSach.ViewModels.AddressItem a) { f.SelectedAddressId=a.Id; f.SelectedAddressVersion=a.Version; f.Name=a.Name; f.Phone=a.Phone; f.Address=a.Line; f.City=a.City; f.Ward=""; }
        private static bool RegisteredAccount(string email) {
            using (var db = new DatabaseDataContext())
                return db.Users.Any(u => u.Email == email);
        }
        private static string NormalizeEmail(string email) {
            email = (email ?? "").Trim().ToLowerInvariant();
            if (email.Length == 0 || email.Length > 255 || email.Any(c => c > 127)) return null;
            try { return new MailAddress(email).Address == email ? email : null; }
            catch (Exception e) when (e is FormatException || e is ArgumentException) { return null; }
        }
        private bool AccountLookupAllowed(string email) {
            return RegistrationOtp.Consume("checkout:account-lookup", email, Request.UserHostAddress, 30);
        }
        private object OtpResponse(CheckoutOtpStatus status, bool registered, string message = null) {
            return new { success = true, registered = registered, message = message,
                serverUtc = status.ServerUtc.ToString("o"), resendUtc = status.ResendUtc > status.ServerUtc ? status.ResendUtc.ToString("o") : null,
                expiresUtc = status.CodeExpiresUtc > status.ServerUtc ? status.CodeExpiresUtc.ToString("o") : null,
                pending = status.Pending, verified = status.Verified, issue = status.Issue, limitReached = status.LimitReached };
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult BeginLogin(string token, string name, string email, string phone, string city, string ward, string address) {
            var f = Flow;
            if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return View("Expired");
            f.Name = (name ?? "").Trim().Substring(0, Math.Min(128, (name ?? "").Trim().Length));
            f.Email = (email ?? "").Trim().Length <= 255 ? (email ?? "").Trim() : "";
            f.Phone = (phone ?? "").Trim().Length <= 20 ? (phone ?? "").Trim() : "";
            f.City = (city ?? "").Trim().Length <= 100 ? (city ?? "").Trim() : "";
            f.Ward = (ward ?? "").Trim().Length <= 100 ? (ward ?? "").Trim() : "";
            f.Address = (address ?? "").Trim().Length <= 255 ? (address ?? "").Trim() : "";
            Session["checkout-login-intent"] = true;
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
        }
        [RequirePermission(Permissions.Checkout, AllowGuest = true)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult BuyNow(long bookId, int quantity) {
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try { Create(quotes.BuyNow(bookId, quantity)); return Json(new { redirect = Url.Action("Index") }); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Checkout, Permissions.Cart)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult FromCart(long[] ids, string confirmedVoucher) {
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try {
                var f=Create(quotes.Cart(CustomerId.Value, ids)); var selected=Session["cart-voucher"] as VoucherSelection;
                if(PermissionService.Default.Can(User, Permissions.VoucherUse) && selected!=null && selected.UserId==CustomerId.Value && !string.IsNullOrEmpty(confirmedVoucher) && string.Equals(selected.Code,confirmedVoucher,StringComparison.OrdinalIgnoreCase)) {
                    try { var voucher=new VoucherService().Validate(CustomerId.Value,selected.Code,f.Quote.Subtotal); f.VoucherCode=voucher.Code; f.VoucherDiscount=voucher.Discount; }
                    catch(VoucherException ex) { Session.Remove("cart-voucher"); TempData["CheckoutNotice"]=ex.Message+" Vui lòng chọn lại mã."; }
                }
                return Json(new { redirect = Url.Action("Index") });
            }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Checkout, AllowGuest = true)]
        [HttpGet] public ActionResult Index() {
            var f = Flow; if (f == null) return View("Expired"); if (f.OrderId.HasValue) return RedirectToAction("Success");
            if(f.UserId.HasValue && !string.IsNullOrEmpty(f.VoucherCode)) {
                if (!PermissionService.Default.Can(User, Permissions.VoucherUse)) return new HttpStatusCodeResult(403);
                try { VerifyCurrentQuote(f); var voucher=new VoucherService().Validate(f.UserId.Value,f.VoucherCode,f.Quote.Subtotal); f.VoucherDiscount=voucher.Discount; }
                catch(InvalidOperationException ex) { f.VoucherCode=null; f.VoucherDiscount=0; Session.Remove("cart-voucher"); TempData["CheckoutNotice"]=ex is VoucherException?ex.Message:"Sản phẩm đã thay đổi. Vui lòng kiểm tra lại trước khi áp dụng mã."; }
            }
            if(f.UserId.HasValue) {
                f.Addresses=new AddressService().List(f.UserId.Value);
                if(TempData["CheckoutSelectAddress"] is long) { var added=(long)TempData["CheckoutSelectAddress"]; var item=f.Addresses.SingleOrDefault(x=>x.Id==added && AddressService.Usable(x)); if(item!=null) SelectAddress(f,item); }
            }
            if (!f.UserId.HasValue && !string.IsNullOrWhiteSpace(f.Email) &&
                string.Equals(f.Verification.VerifiedEmail, f.Email, StringComparison.OrdinalIgnoreCase))
                ViewBag.CheckoutLoginRequired = RegisteredAccount(f.Email);
            return View(f);
        }
        private void VerifyCurrentQuote(CheckoutFlow f) {
            var fresh=f.Quote.Lines.Any(x=>x.CartItemId.HasValue)
                ? quotes.Cart(f.UserId.Value,f.Quote.Lines.Select(x=>x.CartItemId.Value).ToArray())
                : quotes.BuyNow(f.Quote.Lines[0].BookId,f.Quote.Lines[0].Quantity);
            if(fresh.Lines.Count!=f.Quote.Lines.Count || fresh.Lines.Any(x=>!f.Quote.Lines.Any(y=>y.BookId==x.BookId && y.CartItemId==x.CartItemId && y.Quantity==x.Quantity && y.UnitPrice==x.UnitPrice)))
                throw new VoucherException("Sản phẩm hoặc giá đã thay đổi. Vui lòng mở lại thanh toán.");
        }
        [RequirePermission(Permissions.Checkout, Permissions.VoucherRead, Permissions.VoucherUse)]
        [HttpPost,ValidateAntiForgeryToken]
        public ActionResult Voucher(string token,string operation,string code) {
            var f=Flow; if(f==null || !f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token,token)) { Response.SuppressFormsAuthenticationRedirect=true; return new HttpStatusCodeResult(401); }
            if(operation=="remove") { f.VoucherCode=null;f.VoucherDiscount=0;return Json(new {success=true,code="",discount=0m,subtotal=f.Quote.Subtotal}); }
            if(operation!="apply" && operation!="choices" && operation!="preview") return Error("Yêu cầu không hợp lệ.");
            if(operation=="apply" && string.IsNullOrWhiteSpace(code)) return Error("Vui lòng nhập mã giảm giá.");
            try {
                VerifyCurrentQuote(f); var service=new VoucherService();
                if(operation=="choices") return Json(new {success=true,subtotal=f.Quote.Subtotal,choices=service.List(f.UserId.Value,f.Quote.Subtotal)});
                if(operation=="apply" && !RegistrationOtp.Consume("voucher-apply",f.UserId.Value.ToString(),Request.UserHostAddress ?? "",30)) return Error("Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.");
                var selected=operation=="apply"?code:f.VoucherCode;
                if(string.IsNullOrEmpty(selected)) return Json(new {success=true,code="",discount=0m,subtotal=f.Quote.Subtotal});
                var result=service.Validate(f.UserId.Value,selected,f.Quote.Subtotal); f.VoucherCode=result.Code;f.VoucherDiscount=result.Discount;
                return Json(new {success=true,code=result.Code,discount=result.Discount,subtotal=f.Quote.Subtotal});
            } catch(VoucherException ex) { if(operation=="preview"){f.VoucherCode=null;f.VoucherDiscount=0;}return Error(ex.Message); }
            catch(InvalidOperationException) { if(operation=="preview"){f.VoucherCode=null;f.VoucherDiscount=0;}return Error("Sản phẩm đã thay đổi. Vui lòng mở lại thanh toán."); }
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> CheckEmail(string token, string email, long version = 0) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var normalized = NormalizeEmail(email); if (normalized == null) return Error("Email không hợp lệ.");
            if (!AccountLookupAllowed(normalized)) {
                Response.StatusCode = 429; Response.TrySkipIisCustomErrors = true;
                return Json(new { message = "Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau." });
            }
            if (version < f.EmailRevision || (version == f.EmailRevision && f.SelectedEmail != null && f.SelectedEmail != normalized))
                return Error("Phiên email đã thay đổi. Vui lòng tải lại trang để tiếp tục.");
            f.EmailRevision = version; f.SelectedEmail = normalized; f.Email = normalized;
            await f.Verification.SelectEmailAsync(normalized);
            var registered = RegisteredAccount(normalized);
            return Json(OtpResponse(await f.Verification.StatusAsync(normalized), registered));
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> SendCode(string token, string email, string name) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var normalized = NormalizeEmail(email); if (normalized == null) return Error("Email không hợp lệ.");
            if (f.SelectedEmail != normalized) return Error("Vui lòng kiểm tra lại email trước khi gửi mã.");
            if (!AccountLookupAllowed(normalized)) return Error("Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau.");
            if (RegisteredAccount(normalized)) return Error("Email này đã được đăng ký, vui lòng đăng nhập.");
            var err = await f.Verification.SendAsync(normalized, name, Request.UserHostAddress);
            if (err != null) return Error(err);
            f.Email = normalized;
            return Json(OtpResponse(await f.Verification.StatusAsync(normalized), false, "Mã xác thực đã được gửi."));
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyCode(string token, string email, string code, string issue) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var normalized = NormalizeEmail(email); if (normalized == null) return Error("Email không hợp lệ.");
            if (f.SelectedEmail != normalized) return Error("Vui lòng kiểm tra lại email trước khi xác thực.");
            if (!AccountLookupAllowed(normalized)) return Error("Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau.");
            if (RegisteredAccount(normalized)) { var state = await f.Verification.StatusAsync(normalized); await f.Verification.InvalidateAsync(normalized, state.Issue); return Error("Email này đã được đăng ký, vui lòng đăng nhập."); }
            var err = await f.Verification.VerifyAsync(normalized, code, issue, Request.UserHostAddress);
            if (err != null) return Error(err);
            f.Email = normalized;
            if (RegisteredAccount(normalized)) { var state = await f.Verification.StatusAsync(normalized); await f.Verification.InvalidateAsync(normalized, state.Issue); return Error("Email này đã được đăng ký, vui lòng đăng nhập."); }
            return Json(OtpResponse(await f.Verification.StatusAsync(normalized), false, "Email đã xác thực thành công."));
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> InvalidateEmail(string token, string email, string issue) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            await f.Verification.InvalidateAsync(email, issue);
            return Json(new { success = true });
        }
        [RequirePermission(Permissions.Checkout, AllowGuest = true)]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> Place(string token, string name, string email, string phone, string city, string ward, string address, long? selectedAddressId, string selectedAddressVersion, bool addressConfirmed = false) {
            var f = Flow; if (f == null) return View("Expired");
            if (!AuthSessions.FixedTimeEquals(f.Token, token)) return View("Expired");
            if (f.OrderId.HasValue) return RedirectToAction("Success");
            name = (name ?? "").Trim(); email = (email ?? "").Trim().ToLowerInvariant(); phone = (phone ?? "").Trim();
            city = (city ?? "").Trim(); ward = (ward ?? "").Trim(); address = (address ?? "").Trim();
            f.Name = name; f.Email = email; f.Phone = phone; f.City = city; f.Ward = ward; f.Address = address;
            if (!string.IsNullOrEmpty(f.VoucherCode) && !PermissionService.Default.Can(User, Permissions.VoucherUse)) return new HttpStatusCodeResult(403);
            if (f.UserId.HasValue && selectedAddressId.HasValue && !PermissionService.Default.Can(User, Permissions.Addresses)) return new HttpStatusCodeResult(403);
            if(!f.UserId.HasValue && selectedAddressId.HasValue) return new HttpStatusCodeResult(400);
            if(selectedAddressId.HasValue && !addressConfirmed) ModelState.AddModelError("", "Vui lòng xác nhận địa chỉ đã gồm phường hoặc xã trước khi đặt hàng.");
            f.SelectedAddressId=selectedAddressId; f.SelectedAddressVersion=selectedAddressVersion;
            var joined = address + (selectedAddressId.HasValue ? "" : ", " + ward) + ", " + city;
            bool validEmail;
            try { validEmail = new MailAddress(email).Address == email && email.Length <= 255; } catch (Exception e) when (e is FormatException || e is ArgumentException) { validEmail = false; }
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || !validEmail ||
                !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^(0[0-9]{9}|\+84[0-9]{9})$") ||
                city.Length == 0 || (!selectedAddressId.HasValue && ward.Length == 0) || address.Length == 0 || joined.Length > 512 ||
                (name + city + ward + address).Any(char.IsControl)) ModelState.AddModelError("", "Vui lòng kiểm tra họ tên, email, số điện thoại Việt Nam và địa chỉ giao hàng.");
            if (!f.UserId.HasValue && (!string.Equals(f.SelectedEmail, email, StringComparison.Ordinal) || !string.Equals(f.Verification.VerifiedEmail, email, StringComparison.Ordinal)))
                ModelState.AddModelError("", "Vui lòng xác thực email người nhận trước khi đặt hàng.");
            if (!f.UserId.HasValue && validEmail) {
                if (!AccountLookupAllowed(email)) ModelState.AddModelError("", "Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau.");
                else if (RegisteredAccount(email)) ModelState.AddModelError("", "Email này đã được đăng ký, vui lòng đăng nhập.");
            }
            if (f.UserId.HasValue) using (var db = new DatabaseDataContext()) {
                var accountEmail = db.Users.Where(x => x.UserId == f.UserId.Value && x.IsActive).Select(x => x.Email).SingleOrDefault();
                if (accountEmail == null || !string.Equals(accountEmail.Trim(), email, StringComparison.OrdinalIgnoreCase))
                    ModelState.AddModelError("", "Vui lòng sử dụng email của tài khoản đang đăng nhập.");
            }
            if (!ModelState.IsValid) return View("Index", f);
            try {
                f.OrderId = new CheckoutOrderService().Place(f.OrderCode, f.UserId, f.Quote, name, email, phone, joined, selectedAddressId, selectedAddressVersion, address, city, f.VoucherCode, f.VoucherDiscount);
                Session.Remove("cart-voucher");
                try { using (var db = new DatabaseDataContext()) { var saved=db.Orders.Where(x=>x.OrderId==f.OrderId.Value && x.OrderCode==f.OrderCode && x.UserId==f.UserId).Select(x=>new{x.CreatedAtUtc,x.Subtotal,x.DiscountTotal,x.ShippingFee}).Single(); f.OrderCreatedAtUtc=saved.CreatedAtUtc; f.OrderSubtotal=saved.Subtotal;f.OrderDiscount=saved.DiscountTotal;f.OrderShipping=saved.ShippingFee;var savedCode=(from r in db.CouponRedemptions join c in db.Coupons on r.CouponId equals c.CouponId where r.OrderId==f.OrderId.Value && r.UserId==f.UserId select c.Code).SingleOrDefault();f.OrderVoucherCode=savedCode==null?null:(f.VoucherCode ?? savedCode); } }
                catch (Exception) { TempData["EmailStatus"] = "Đơn hàng đã được tạo; chưa thể lấy thông tin để gửi email xác nhận."; return RedirectToAction("Success"); }
                try {
                    await EmailService.SendOrderConfirmationAsync(new OrderEmailDetails { OrderCode = f.OrderCode, CreatedAtUtc = f.OrderCreatedAtUtc,
                        BuyerName = name, BuyerEmail = email, OrderStatus = "Chờ xác nhận", PaymentStatus = "Chưa thanh toán",
                        PaymentMethod = "Thanh toán khi nhận hàng", Subtotal = f.OrderSubtotal, Discount=f.OrderDiscount, ShippingFee = f.OrderShipping, VoucherCode=f.OrderVoucherCode,
                        Lines = f.Quote.Lines.Select(x => new OrderEmailLine { Title = x.Title, Quantity = x.Quantity, UnitPrice = x.UnitPrice }).ToList() });
                    TempData["EmailStatus"] = "Email xác nhận đã được gửi.";
                } catch (Exception) {
                    System.Diagnostics.Trace.TraceWarning("Could not send order confirmation email.");
                    TempData["EmailStatus"] = "Đơn hàng đã được tạo; chưa gửi được email xác nhận.";
                }
                return RedirectToAction("Success");
            } catch (InvalidOperationException e) {
                if(e is VoucherException) { f.VoucherCode=null; f.VoucherDiscount=0; Session.Remove("cart-voucher"); }
                if (f.UserId.HasValue && selectedAddressId.HasValue && e.Message.StartsWith("Địa chỉ đã thay đổi",StringComparison.Ordinal)) { f.SelectedAddressId=null; f.SelectedAddressVersion=null; f.Addresses=new AddressService().List(f.UserId.Value); }
                if (e.Message.StartsWith("Giá sách đã thay đổi", StringComparison.Ordinal)) {
                    f.VoucherCode=null; f.VoucherDiscount=0; Session.Remove("cart-voucher");
                    try {
                        f.Quote = f.UserId.HasValue && f.Quote.Lines.Any(x => x.CartItemId.HasValue)
                            ? quotes.Cart(f.UserId.Value, f.Quote.Lines.Select(x => x.CartItemId.Value).ToArray())
                            : quotes.BuyNow(f.Quote.Lines[0].BookId, f.Quote.Lines[0].Quantity);
                        ModelState.AddModelError("", "Giá đã thay đổi. Vui lòng xem tổng tiền mới và xác nhận lại.");
                    } catch (InvalidOperationException) { ModelState.AddModelError("", "Sản phẩm đã thay đổi, vui lòng chọn lại."); }
                } else ModelState.AddModelError("", e.Message);
                return View("Index", f);
            }
            catch (System.Data.SqlClient.SqlException) { ModelState.AddModelError("", "Không thể hoàn tất đơn hàng. Vui lòng kiểm tra lại và thử lại."); return View("Index", f); }
        }
        [RequirePermission(Permissions.Checkout, Permissions.Addresses)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult AddAddressFromCheckout(string token, string name, string phone, string city, string ward, string address) {
            var f=Flow; if(f==null || !f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token,token)) return View("Expired");
            f.Name=name; f.Phone=phone; f.City=city; f.Ward=ward; f.Address=address; f.SelectedAddressId=null; f.SelectedAddressVersion=null;
            return RedirectToAction("CreateAddress","Account",new { fromCheckout=true });
        }
        [RequirePermission(Permissions.Checkout, AllowGuest = true)]
        [HttpGet] public ActionResult Success() { var f = Flow; if (f == null || !f.OrderId.HasValue) return View("Expired"); return View(f); }
        private ActionResult Error(string message) { Response.StatusCode = 400; Response.TrySkipIisCustomErrors = true; return Json(new { message }); }
        protected override void OnException(ExceptionContext context) {
            if (context.Exception is System.Data.SqlClient.SqlException || context.Exception is System.Transactions.TransactionException || context.Exception is TimeoutException) {
                context.ExceptionHandled = true; Response.StatusCode = 503; Response.TrySkipIisCustomErrors = true;
                context.Result = Request.IsAjaxRequest()
                    ? (ActionResult)Json(new { message = "Không thể xử lý thanh toán lúc này. Vui lòng thử lại." })
                    : new HttpStatusCodeResult(503, "Checkout temporarily unavailable");
                return;
            }
            base.OnException(context);
        }
    }
}
