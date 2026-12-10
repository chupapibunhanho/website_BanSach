using System;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Models;
using webstie_BanSach.Security;
using webstie_BanSach.Services;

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
        public System.Collections.Generic.IList<CheckoutAddressOption> Addresses;
    }
    public sealed class CheckoutAddressOption
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
    }
    public sealed class CheckoutController : Controller
    {
        private readonly CheckoutQuoteService quotes = new CheckoutQuoteService();
        private long? CustomerId {
            get { long id; return User != null && User.Identity.IsAuthenticated && User.IsInRole("CUSTOMER") && long.TryParse(User.Identity.Name, out id) ? (long?)id : null; }
        }
        private bool Forbidden { get { return User != null && User.Identity.IsAuthenticated && !User.IsInRole("CUSTOMER"); } }
        private CheckoutFlow Flow {
            get {
                var f = Session["checkout-flow"] as CheckoutFlow;
                if (f == null && CustomerId.HasValue && !Forbidden) {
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
                return f != null && f.ExpiresUtc > DateTime.UtcNow && f.UserId == CustomerId && !Forbidden ? f : null;
            }
        }
        protected override void OnActionExecuting(ActionExecutingContext filterContext) {
            base.OnActionExecuting(filterContext); Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
            if (Forbidden) filterContext.Result = new HttpStatusCodeResult(403);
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
                f.Addresses = db.Addresses.Where(x => x.UserId == f.UserId.Value && !x.IsDeleted).OrderByDescending(x => x.IsDefault)
                    .Select(x => new CheckoutAddressOption { Id = x.AddressId, Name = x.RecipientName, Phone = x.PhoneNumber, Address = x.AddressLine1, City = x.City }).ToList();
                var a = f.Addresses.FirstOrDefault();
                if (a != null) { f.Name = a.Name; f.Phone = a.Phone; f.Address = a.Address; f.City = a.City; }
            }
        }
        private static bool RegisteredCustomer(string email) {
            using (var db = new DatabaseDataContext())
                return (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId
                        where u.Email == email && r.RoleName == "CUSTOMER" select u.UserId).Any();
        }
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
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult BuyNow(long bookId, int quantity) {
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try { Create(quotes.BuyNow(bookId, quantity)); return Json(new { redirect = Url.Action("Index") }); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult FromCart(long[] ids) {
            if (!CustomerId.HasValue) { Response.SuppressFormsAuthenticationRedirect = true; return new HttpStatusCodeResult(401); }
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try { Create(quotes.Cart(CustomerId.Value, ids)); return Json(new { redirect = Url.Action("Index") }); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [HttpGet] public ActionResult Index() {
            var f = Flow; if (f == null) return View("Expired"); if (f.OrderId.HasValue) return RedirectToAction("Success");
            if (!f.UserId.HasValue && !string.IsNullOrWhiteSpace(f.Email) &&
                string.Equals(f.Verification.VerifiedEmail, f.Email, StringComparison.OrdinalIgnoreCase))
                ViewBag.CheckoutLoginRequired = RegisteredCustomer(f.Email);
            return View(f);
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> SendCode(string token, string email, string name) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var err = await f.Verification.SendAsync(email, name, Request.UserHostAddress);
            if (err == null) f.Email = (email ?? "").Trim().ToLowerInvariant();
            return err == null ? Json(new { success = true, message = "Mã xác thực đã được gửi." }) : Error(err);
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyCode(string token, string email, string code) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var err = await f.Verification.VerifyAsync(email, code, Request.UserHostAddress);
            if (err != null) return Error(err);
            var normalized = (email ?? "").Trim().ToLowerInvariant();
            f.Email = normalized;
            return RegisteredCustomer(normalized)
                ? Json(new { success = true, loginRequired = true, message = "Email này đã có tài khoản khách hàng. Vui lòng đăng nhập để tiếp tục hoặc dùng email khác." })
                : Json(new { success = true, loginRequired = false, message = "Đã xác thực email." });
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> InvalidateEmail(string token) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            await f.Verification.InvalidateAsync();
            return Json(new { success = true });
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> Place(string token, string name, string email, string phone, string city, string ward, string address) {
            var f = Flow; if (f == null) return View("Expired");
            if (!AuthSessions.FixedTimeEquals(f.Token, token)) return View("Expired");
            if (f.OrderId.HasValue) return RedirectToAction("Success");
            name = (name ?? "").Trim(); email = (email ?? "").Trim().ToLowerInvariant(); phone = (phone ?? "").Trim();
            city = (city ?? "").Trim(); ward = (ward ?? "").Trim(); address = (address ?? "").Trim();
            f.Name = name; f.Email = email; f.Phone = phone; f.City = city; f.Ward = ward; f.Address = address;
            var joined = address + ", " + ward + ", " + city;
            bool validEmail;
            try { validEmail = new MailAddress(email).Address == email && email.Length <= 255; } catch (Exception e) when (e is FormatException || e is ArgumentException) { validEmail = false; }
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || !validEmail ||
                !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^(0[0-9]{9}|\+84[0-9]{9})$") ||
                city.Length == 0 || ward.Length == 0 || address.Length == 0 || joined.Length > 512 ||
                (name + city + ward + address).Any(char.IsControl)) ModelState.AddModelError("", "Vui lòng kiểm tra họ tên, email, số điện thoại Việt Nam và địa chỉ giao hàng.");
            if (!f.UserId.HasValue && !string.Equals(f.Verification.VerifiedEmail, email, StringComparison.Ordinal))
                ModelState.AddModelError("", "Vui lòng xác thực email người nhận trước khi đặt hàng.");
            if (!f.UserId.HasValue && string.Equals(f.Verification.VerifiedEmail, email, StringComparison.Ordinal) && RegisteredCustomer(email))
                ModelState.AddModelError("", "Email này đã có tài khoản khách hàng. Vui lòng đăng nhập để tiếp tục hoặc dùng email khác.");
            if (f.UserId.HasValue) using (var db = new DatabaseDataContext()) {
                var accountEmail = db.Users.Where(x => x.UserId == f.UserId.Value && x.IsActive).Select(x => x.Email).SingleOrDefault();
                if (accountEmail == null || !string.Equals(accountEmail.Trim(), email, StringComparison.OrdinalIgnoreCase))
                    ModelState.AddModelError("", "Vui lòng sử dụng email của tài khoản đang đăng nhập.");
            }
            if (!ModelState.IsValid) return View("Index", f);
            try {
                f.OrderId = new CheckoutOrderService().Place(f.OrderCode, f.UserId, f.Quote, name, email, phone, joined);
                try { using (var db = new DatabaseDataContext()) f.OrderCreatedAtUtc = db.Orders.Where(x => x.OrderId == f.OrderId.Value).Select(x => x.CreatedAtUtc).Single(); }
                catch (Exception) { TempData["EmailStatus"] = "Đơn hàng đã được tạo; chưa thể lấy thông tin để gửi email xác nhận."; return RedirectToAction("Success"); }
                try {
                    await EmailService.SendOrderConfirmationAsync(new OrderEmailDetails { OrderCode = f.OrderCode, CreatedAtUtc = f.OrderCreatedAtUtc,
                        BuyerName = name, BuyerEmail = email, OrderStatus = "Chờ xác nhận", PaymentStatus = "Chưa thanh toán",
                        PaymentMethod = "Thanh toán khi nhận hàng", Subtotal = f.Quote.Subtotal, ShippingFee = CheckoutOrderService.ShippingFee,
                        Lines = f.Quote.Lines.Select(x => new OrderEmailLine { Title = x.Title, Quantity = x.Quantity, UnitPrice = x.UnitPrice }).ToList() });
                    TempData["EmailStatus"] = "Email xác nhận đã được gửi.";
                } catch (Exception) {
                    System.Diagnostics.Trace.TraceWarning("Could not send order confirmation email.");
                    TempData["EmailStatus"] = "Đơn hàng đã được tạo; chưa gửi được email xác nhận.";
                }
                return RedirectToAction("Success");
            } catch (InvalidOperationException e) {
                if (e.Message.StartsWith("Giá sách đã thay đổi", StringComparison.Ordinal)) {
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
