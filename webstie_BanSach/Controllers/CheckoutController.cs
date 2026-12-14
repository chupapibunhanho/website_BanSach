using System;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Business.Customer;
using webstie_BanSach.ViewModels;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;

namespace webstie_BanSach.Controllers
{
    public sealed class CheckoutController : Controller
    {
        private readonly CheckoutService _biz = new CheckoutService();
        private long? CustomerId => (User as CustomerPrincipal)?.UserId;

        private CheckoutFlow Flow
        {
            get
            {
                var f = Session["checkout-flow"] as CheckoutFlow;
                if (f == null && CustomerId.HasValue)
                {
                    f = CheckoutHandoff.Consume(HttpContext, CustomerId.Value);
                    try
                    {
                        if (!_biz.Resume(f, CustomerId.Value, out var priceChanged)) return null;
                        if (priceChanged) TempData["CheckoutNotice"] = "Giá sách đã thay đổi. Vui lòng kiểm tra lại trước khi đặt hàng.";
                        Session["checkout-flow"] = f;
                    }
                    catch (InvalidOperationException)
                    {
                        TempData["CheckoutError"] = "Sách không còn bán, không đủ tồn kho hoặc tài khoản không còn hợp lệ. Vui lòng chọn lại sản phẩm.";
                        return null;
                    }
                }
                return f != null && f.ExpiresUtc > DateTime.UtcNow && f.UserId == CustomerId ? f : null;
            }
        }

        private ActionResult EmailResponse(CheckoutEmailResult result, string message = null)
        {
            if (result.Limited)
            {
                Response.StatusCode = 429;
                Response.TrySkipIisCustomErrors = true;
                return Json(new { message = result.Error });
            }
            if (result.Error != null) return Error(result.Error);
            var status = result.Status;
            return Json(new { success = true, registered = result.Registered, message = message,
                serverUtc = status.ServerUtc.ToString("o"), resendUtc = status.ResendUtc > status.ServerUtc ? status.ResendUtc.ToString("o") : null,
                expiresUtc = status.CodeExpiresUtc > status.ServerUtc ? status.CodeExpiresUtc.ToString("o") : null,
                pending = status.Pending, verified = status.Verified, issue = status.Issue, limitReached = status.LimitReached });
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
            try { Session["checkout-flow"] = _biz.BuyNow(CustomerId, bookId, quantity); return Json(new { redirect = Url.Action("Index") }); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Checkout, Permissions.Cart)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult FromCart(long[] ids, string confirmedVoucher) {
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try {
                var selected = PermissionService.Default.Can(User, Permissions.VoucherUse)
                    ? Session["cart-voucher"] as VoucherSelection : null;
                Session["checkout-flow"] = _biz.FromCart(CustomerId.Value, ids, selected, confirmedVoucher, out var notice);
                if (notice != null) { Session.Remove("cart-voucher"); TempData["CheckoutNotice"] = notice; }
                return Json(new { redirect = Url.Action("Index") });
            }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Checkout, AllowGuest = true)]
        [HttpGet] public ActionResult Index() {
            var f = Flow; if (f == null) return View("Expired"); if (f.OrderId.HasValue) return RedirectToAction("Success");
            if(f.UserId.HasValue && !string.IsNullOrEmpty(f.VoucherCode)) {
                if (!PermissionService.Default.Can(User, Permissions.VoucherUse)) return new HttpStatusCodeResult(403);
                var notice = _biz.RefreshVoucher(f);
                if (notice != null) { Session.Remove("cart-voucher"); TempData["CheckoutNotice"] = notice; }
            }
            if(f.UserId.HasValue) {
                _biz.RefreshAddresses(f, TempData["CheckoutSelectAddress"] as long?);
            }
            if (!f.UserId.HasValue && !string.IsNullOrWhiteSpace(f.Email) &&
                string.Equals(f.Verification.VerifiedEmail, f.Email, StringComparison.OrdinalIgnoreCase))
                ViewBag.CheckoutLoginRequired = _biz.RegisteredAccount(f.Email);
            return View(f);
        }
        [RequirePermission(Permissions.Checkout, Permissions.VoucherRead, Permissions.VoucherUse)]
        [HttpPost,ValidateAntiForgeryToken]
        public ActionResult Voucher(string token,string operation,string code) {
            var f=Flow; if(f==null || !f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token,token)) { Response.SuppressFormsAuthenticationRedirect=true; return new HttpStatusCodeResult(401); }
            try
            {
                var choices = _biz.Voucher(f, operation, code, Request.UserHostAddress);
                if (choices != null) return Json(new { success = true, subtotal = f.Quote.Subtotal, choices });
                return Json(new { success = true, code = f.VoucherCode ?? "", discount = f.VoucherDiscount, subtotal = f.Quote.Subtotal });
            }
            catch (VoucherException ex) { return Error(ex.Message); }
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> CheckEmail(string token, string email, long version = 0) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var result = await _biz.CheckEmailAsync(f, email, version, Request.UserHostAddress);
            return EmailResponse(result);
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> SendCode(string token, string email, string name) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var result = await _biz.SendCodeAsync(f, email, name, Request.UserHostAddress);
            return EmailResponse(result, "Mã xác thực đã được gửi.");
        }
        [GuestOnly]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyCode(string token, string email, string code, string issue) {
            var f = Flow; if (f == null || f.UserId.HasValue || !AuthSessions.FixedTimeEquals(f.Token, token)) return new HttpStatusCodeResult(400);
            var result = await _biz.VerifyCodeAsync(f, email, code, issue, Request.UserHostAddress);
            return EmailResponse(result, "Email đã xác thực thành công.");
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
            f.SelectedAddressId = selectedAddressId;
            f.SelectedAddressVersion = selectedAddressVersion;
            foreach (var error in _biz.ValidateDelivery(f, addressConfirmed, Request.UserHostAddress))
                ModelState.AddModelError("", error);
            if (!ModelState.IsValid) return View("Index", f);
            try
            {
                TempData["EmailStatus"] = await _biz.PlaceAsync(f);
                Session.Remove("cart-voucher");
                return RedirectToAction("Success");
            }
            catch (InvalidOperationException e)
            {
                var message = _biz.Recover(f, e, out var removeVoucher);
                if (removeVoucher) Session.Remove("cart-voucher");
                ModelState.AddModelError("", message);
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
