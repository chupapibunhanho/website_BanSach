using System;
using System.Linq;
using System.Net.Mail;
using System.Transactions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.SessionState;
using webstie_BanSach.Business.Customer;
using webstie_BanSach.Security;
using webstie_BanSach.ViewModels;
using webstie_BanSach.Security.Rbac;

namespace webstie_BanSach.Controllers
{
    public class AccountController : Controller
    {
        private readonly AccountService _biz = new AccountService();

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            var flow = Session == null ? null : Session["checkout-flow"] as CheckoutFlow;
            if (flow != null && !flow.UserId.HasValue && flow.ExpiresUtc > DateTime.UtcNow &&
                Session["checkout-login-intent"] is bool && (bool)Session["checkout-login-intent"])
                ViewBag.CheckoutReturnUrl = Url.Action("Index", "Checkout");
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            NoCache();
            if (User.Identity.IsAuthenticated) return RedirectAfterLogin(User.IsInRole("ADMIN"), returnUrl);
            var saved = Request.Cookies["bookstore_remember_email"]; var savedEmail = saved == null ? "" : HttpUtility.UrlDecode(saved.Value ?? "");
            var checkoutFlow = Session["checkout-flow"] as CheckoutFlow;
            if (Session["checkout-login-intent"] is bool && (bool)Session["checkout-login-intent"] &&
                checkoutFlow != null && !checkoutFlow.UserId.HasValue && checkoutFlow.ExpiresUtc > DateTime.UtcNow &&
                string.Equals(returnUrl, Url.Action("Index", "Checkout"), StringComparison.OrdinalIgnoreCase))
                return View(new LoginViewModel { ReturnUrl = returnUrl, Email = checkoutFlow.Email ?? "" });
            return View(new LoginViewModel { ReturnUrl = returnUrl, Email = !string.IsNullOrEmpty(savedEmail) && savedEmail.Length <= 255 && ValidEmail(savedEmail) ? savedEmail : "" });
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            NoCache();
            if (model == null) model = new LoginViewModel();
            model.Email = (model.Email ?? "").Trim();
            if (User.Identity.IsAuthenticated) return RedirectAfterLogin(User.IsInRole("ADMIN"), model.ReturnUrl);
            if (string.IsNullOrEmpty(model.Email)) ModelState.AddModelError("Email", "Vui lòng nhập email.");
            else if (model.Email.Length > 255 || !ValidEmail(model.Email)) ModelState.AddModelError("Email", "Vui lòng nhập email hợp lệ.");
            if (string.IsNullOrEmpty(model.Password)) ModelState.AddModelError("Password", "Vui lòng nhập mật khẩu.");
            else if (model.Password.Length > 255) ModelState.AddModelError("Password", "Mật khẩu không hợp lệ.");
            if (!ModelState.IsValid) return View(model);
            try
            {
                var user = _biz.Login(model, Request.UserHostAddress ?? "");
                var failed = user.Failure;
                if (failed != null)
                {
                    if (failed.Locked) ViewBag.LockedUntil = failed.LockedUntilUtc.ToString("o");
                    else ModelState.AddModelError("", failed.Count % 5 == 4 ? "Email hoặc mật khẩu không chính xác. Bạn còn 1 lần thử trước khi bị khóa tạm thời." : "Email hoặc mật khẩu không chính xác.");
                    return View(model);
                }
                var roleName = user.RoleName;
                var checkoutFlow = Session["checkout-flow"] as CheckoutFlow;
                var transferCheckout = string.Equals(roleName, "CUSTOMER", StringComparison.OrdinalIgnoreCase) &&
                    checkoutFlow != null && !checkoutFlow.UserId.HasValue && !checkoutFlow.OrderId.HasValue && checkoutFlow.ExpiresUtc > DateTime.UtcNow;
                if (Session != null) { Session.Clear(); Session.Abandon(); var manager = new SessionIDManager(); manager.RemoveSessionID(System.Web.HttpContext.Current); var id = manager.CreateSessionID(System.Web.HttpContext.Current); manager.SaveSessionID(System.Web.HttpContext.Current, id, out _, out _); }
                SetRememberedEmail(model.Email, model.RememberMe);
                AuthSessions.Issue(HttpContext, user.UserId, model.RememberMe, user.Password, roleName);
                if (transferCheckout) CheckoutHandoff.Issue(HttpContext, checkoutFlow, user.UserId);
                return RedirectAfterLogin(string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase), model.ReturnUrl);
            }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                ModelState.AddModelError("", "Không thể đăng nhập lúc này. Vui lòng thử lại sau."); return View(model);
            }
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult LoginStatus(string email)
        {
            NoCache(); email = (email ?? "").Trim();
            if (email.Length > 255 || !ValidEmail(email)) return Json(new { locked = false });
            var status = AuthSessions.Status(email, Request.UserHostAddress ?? "");
            return Json(new { locked = status.Locked, untilUtc = status.Locked ? status.LockedUntilUtc.ToString("o") : null, serverUtc = DateTime.UtcNow.ToString("o") });
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Register()
        {
            NoCache();
            if (User.Identity.IsAuthenticated) return RedirectAfterLogin(User.IsInRole("ADMIN"), null);
            return View(new RegisterViewModel { FullName = TempData["RegistrationEditName"] as string, Email = TempData["RegistrationEditEmail"] as string });
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterViewModel model)
        {
            NoCache();
            if (User.Identity.IsAuthenticated) return RedirectAfterLogin(User.IsInRole("ADMIN"), null);
            model = model ?? new RegisterViewModel();
            model.FullName = (model.FullName ?? "").Trim(); model.Email = (model.Email ?? "").Trim().ToLowerInvariant();
            if (!AccountService.RegistrationAllowed(Request.UserHostAddress)) { ModelState.AddModelError("", "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau."); return View(model); }
            if (model.FullName.Length == 0 || model.FullName.Length > 128) ModelState.AddModelError("FullName", "Vui lòng nhập họ tên tối đa 128 ký tự.");
            if (model.Email.Length == 0 || model.Email.Length > 255 || !ValidEmail(model.Email) || model.Email.Any(c => c > 127)) ModelState.AddModelError("Email", "Vui lòng nhập email hợp lệ.");
            if (!PasswordPolicy.IsValid(model.Password, model.Email, model.FullName)) ModelState.AddModelError("Password", "Mật khẩu cần 8–255 ký tự, gồm chữ hoa, chữ thường, chữ số, ký tự đặc biệt và không dùng mật khẩu phổ biến hoặc thông tin tài khoản.");
            if (string.IsNullOrEmpty(model.ConfirmPassword) || !string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal)) ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
            if (!model.AgreeTerms) ModelState.AddModelError("AgreeTerms", "Vui lòng đồng ý trước khi đăng ký.");
            if (!ModelState.IsValid) return View(model);
            try {
                var result = await _biz.RegisterAsync(model, Request.UserHostAddress, CurrentRegistration());
                if (result.Error != null) { ModelState.AddModelError(result.Field, result.Error); return View(model); }
                var pending = result.Pending;
                var cookie = new HttpCookie("bookstore_registration", pending.Token) { HttpOnly = true, Secure = Request.IsSecureConnection, SameSite = SameSiteMode.Lax, Expires = pending.ExpiresUtc, Path = Request.ApplicationPath == "/" ? "/" : Request.ApplicationPath };
                Response.Cookies.Add(cookie);
                return RedirectToAction("VerifyRegistration");
            } catch (System.Data.SqlClient.SqlException) {
                ModelState.AddModelError("", "Không thể đăng ký lúc này. Vui lòng thử lại sau."); return View(model);
            } catch (InvalidOperationException) {
                ModelState.AddModelError("", "Không thể đăng ký lúc này. Vui lòng thử lại sau."); return View(model);
            }
        }
        private PendingRegistration CurrentRegistration() { var c = Request.Cookies["bookstore_registration"]; return RegistrationOtp.Get(c == null ? null : c.Value); }
        private void ClearRegistrationCookie() { var cookie = new HttpCookie("bookstore_registration", "") { HttpOnly = true, Secure = Request.IsSecureConnection, SameSite = SameSiteMode.Lax, Expires = DateTime.UtcNow.AddDays(-1), Path = Request.ApplicationPath == "/" ? "/" : Request.ApplicationPath }; Response.Cookies.Add(cookie); }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult VerifyRegistration()
        {
            NoCache(); var p = CurrentRegistration();
            if (p == null) { TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; ClearRegistrationCookie(); return RedirectToAction("Register"); }
            ViewBag.CodeAvailable = p.Mac != null && p.CodeExpiresUtc > DateTime.UtcNow; ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); ViewBag.CodeExpiresUtc = p.CodeExpiresUtc.ToString("o"); ViewBag.ResendUtc = p.ResendUtc.ToString("o"); ViewBag.ServerUtc = DateTime.UtcNow.ToString("o");
            return View();
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ResendRegistrationCode()
        {
            NoCache(); var p = CurrentRegistration();
            if (p == null) { TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; return RedirectToAction("Register"); }
            var error = await RegistrationOtp.SendAsync(p, Request.UserHostAddress);
            TempData["OtpMessage"] = error ?? "Đã gửi mã xác thực mới. Mã cũ không còn hiệu lực.";
            return RedirectToAction("VerifyRegistration");
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> EditRegistration()
        {
            NoCache(); var p = CurrentRegistration();
            if (await RegistrationOtp.TryRemoveForEditAsync(p))
            {
                TempData["RegistrationEditName"] = p.FullName;
                TempData["RegistrationEditEmail"] = p.Email;
            }
            else TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại.";
            ClearRegistrationCookie(); return RedirectToAction("Register");
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyRegistration(string code)
        {
            NoCache(); var p = CurrentRegistration();
            if (p == null) { TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; return RedirectToAction("Register"); }
            try
            {
                var result = await _biz.VerifyRegistrationAsync(p, code, Request.UserHostAddress);
                if (result.CodeError != null)
                {
                    TempData["OtpMessage"] = result.CodeError;
                    TempData["OtpInvalid"] = true;
                    return RedirectToAction("VerifyRegistration");
                }
                ClearRegistrationCookie();
                if (result.Duplicate)
                {
                    TempData["RegistrationError"] = "Email này không thể sử dụng.";
                    return RedirectToAction("Register");
                }
                TempData["RegistrationSuccessName"] = p.FullName;
                TempData["RegistrationSuccessEmail"] = RegistrationOtp.Mask(p.Email);
                return RedirectToAction("RegistrationSuccess");
            }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TransactionException)
            {
                TempData["OtpMessage"] = "Không thể hoàn tất đăng ký lúc này. Vui lòng thử lại.";
                return RedirectToAction("VerifyRegistration");
            }
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult RegistrationSuccess()
        {
            NoCache(); var name = TempData.Peek("RegistrationSuccessName") as string; var email = TempData.Peek("RegistrationSuccessEmail") as string;
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email)) return RedirectToAction("Register");
            ViewBag.Name = name; ViewBag.MaskedEmail = email; return View();
        }
        private const string ResetCookieName = "bookstore_password_reset";
        private const string ResetMessage = "Nếu email thuộc tài khoản hợp lệ, mã xác thực sẽ được gửi đến địa chỉ email của bạn.";
        private PasswordResetSession CurrentPasswordReset() { var c = Request.Cookies[ResetCookieName]; return PasswordResetOtp.Get(c == null ? null : c.Value); }
        private void SetResetCookie(PasswordResetSession p) {
            Response.Cookies.Add(new HttpCookie(ResetCookieName, p == null ? "" : p.Token) { HttpOnly = true, Secure = Request.IsSecureConnection, SameSite = SameSiteMode.Lax, Expires = p == null ? DateTime.UtcNow.AddDays(-1) : p.ExpiresUtc, Path = Request.ApplicationPath == "/" ? "/" : Request.ApplicationPath });
        }
        private static async Task PadResetResponseAsync(System.Diagnostics.Stopwatch watch) { var delay = 2000 - (int)watch.ElapsedMilliseconds; if (delay > 0) await Task.Delay(delay); }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ForwardForgotPassword(string email)
        {
            NoCache();
            TempData["ForgotPasswordPrefill"] = email != null && email.Length <= 255 ? email : "";
            return RedirectToAction("ForgotPassword");
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult ForgotPassword()
        {
            NoCache(); return View(new ForgotPasswordViewModel { Email = TempData["ForgotPasswordPrefill"] as string ?? "" });
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            NoCache(); var timer = System.Diagnostics.Stopwatch.StartNew(); model = model ?? new ForgotPasswordViewModel();
            model.Email = (model.Email ?? "").Trim().ToLowerInvariant();
            if (model.Email.Length == 0 || model.Email.Length > 255 || model.Email.Any(c => c > 127) || !ValidEmail(model.Email)) { ModelState.AddModelError("Email", "Vui lòng nhập email hợp lệ."); return View(model); }
            if (!RegistrationOtp.Consume("password-reset-start", model.Email, Request.UserHostAddress ?? "", 5)) { await PadResetResponseAsync(timer); TempData["ResetNotice"] = ResetMessage; return RedirectToAction("ForgotPassword"); }
            await PasswordResetOtp.RemoveAsync(CurrentPasswordReset()); SetResetCookie(null);
            var p = _biz.StartReset(model.Email);
            if (p == null) { await PadResetResponseAsync(timer); TempData["ResetNotice"] = ResetMessage; return RedirectToAction("ForgotPassword"); }
            await PasswordResetOtp.SendAsync(p, Request.UserHostAddress); await PadResetResponseAsync(timer);
            if (PasswordResetOtp.Get(p.Token) != p) { TempData["ResetNotice"] = ResetMessage; return RedirectToAction("ForgotPassword"); }
            SetResetCookie(p); TempData["ResetNotice"] = ResetMessage; return RedirectToAction("VerifyPasswordReset");
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult VerifyPasswordReset()
        {
            NoCache(); var p = CurrentPasswordReset();
            if (p == null) { SetResetCookie(null); TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (p.Verified) { if (p.ResetUntilUtc > DateTime.UtcNow) return RedirectToAction("ResetPassword"); TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            ViewBag.ResetFlow = ResetFlow(p); ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); ViewBag.CodeAvailable = p.Mac != null && p.CodeExpiresUtc > DateTime.UtcNow;
            ViewBag.CodeExpiresUtc = p.CodeExpiresUtc.ToString("o"); ViewBag.ResendUtc = p.ResendUtc.ToString("o"); ViewBag.ServerUtc = DateTime.UtcNow.ToString("o"); return View();
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyPasswordReset(string code, string flow)
        {
            NoCache(); var p = CurrentPasswordReset();
            if (p == null) { TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!ValidResetFlow(p, flow)) { TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            var error = await PasswordResetOtp.VerifyAsync(p, code, Request.UserHostAddress);
            if (error == null) return RedirectToAction("ResetPassword");
            TempData["ResetOtpError"] = error;
            return RedirectToAction("VerifyPasswordReset");
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ResendPasswordReset(string flow)
        {
            NoCache(); var timer = System.Diagnostics.Stopwatch.StartNew(); var p = CurrentPasswordReset();
            if (p == null) { TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!ValidResetFlow(p, flow)) { TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            var sendResult = await PasswordResetOtp.SendAsync(p, Request.UserHostAddress); await PadResetResponseAsync(timer);
            TempData["ResetNotice"] = sendResult == "wait" ? "Vui lòng đợi trước khi gửi lại mã." : sendResult == "limit" ? "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau." : ResetMessage; return RedirectToAction("VerifyPasswordReset");
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangeResetEmail(string flow)
        {
            NoCache(); var p = CurrentPasswordReset(); if (ValidResetFlow(p, flow)) { await PasswordResetOtp.RemoveAsync(p); SetResetCookie(null); } else TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword");
        }
        private string ResetFlow(PasswordResetSession p) { return RegistrationOtp.Key("password-reset-tab\n" + p.Token); }
        private bool ValidResetFlow(PasswordResetSession p, string flow) { return p != null && AuthSessions.FixedTimeEquals(ResetFlow(p), flow); }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult ResetPassword()
        {
            NoCache(); var p = CurrentPasswordReset(); if (!AccountService.ValidResetGrant(p)) { TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            ViewBag.ResetFlow = ResetFlow(p); ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); return View(new ResetPasswordViewModel());
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetPassword(ResetPasswordViewModel model, string flow)
        {
            NoCache(); var p = CurrentPasswordReset();
            if (p == null) { TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!ValidResetFlow(p, flow)) { TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!AccountService.ValidResetGrant(p)) { TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            ViewBag.ResetFlow = ResetFlow(p);
            ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email);
            model = model ?? new ResetPasswordViewModel();
            if (string.IsNullOrEmpty(model.ConfirmPassword) || !string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal))
                ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
            if (!ModelState.IsValid) return View(model);
            try
            {
                var outcome = await _biz.ResetPasswordAsync(p, model.Password);
                if (outcome == ResetOutcome.Expired)
                {
                    SetResetCookie(null);
                    TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại.";
                    return RedirectToAction("ForgotPassword");
                }
                if (outcome != ResetOutcome.Success)
                {
                    ModelState.AddModelError("Password", outcome == ResetOutcome.WeakPassword
                        ? "Mật khẩu cần 8–255 ký tự, gồm chữ hoa, chữ thường, chữ số, ký tự đặc biệt và không dùng mật khẩu phổ biến hoặc thông tin tài khoản."
                        : "Mật khẩu mới phải khác mật khẩu hiện tại.");
                    return View(model);
                }
                SetResetCookie(null);
                TempData["PasswordResetComplete"] = true;
                return RedirectToAction("PasswordResetSuccess");
            }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TransactionException)
            {
                ModelState.AddModelError("", "Không thể cập nhật mật khẩu lúc này. Vui lòng thử lại.");
                return View(model);
            }
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult PasswordResetSuccess()
        {
            NoCache(); if (!(TempData.Peek("PasswordResetComplete") is bool) || !(bool)TempData.Peek("PasswordResetComplete")) return RedirectToAction("ForgotPassword"); return View();
        }
        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            NoCache(); AuthSessions.Revoke(HttpContext);
            if (Session != null) { Session.Clear(); Session.Abandon(); new SessionIDManager().RemoveSessionID(System.Web.HttpContext.Current); }
            return RedirectToAction("Index", "Home");
        }

        [RequirePermission(Permissions.ProfileRead)]
        [HttpGet]
        public new ActionResult Profile() {
            try {
                var profile = new ProfileService().Get(((CustomerPrincipal)User).UserId);
                if (profile == null) return RedirectToAction("Login");
                ViewBag.ProfileSaved = TempData["ProfileSaved"] is bool && (bool)TempData["ProfileSaved"];
                return View(profile);
            } catch (Exception e) when (e is System.Data.SqlClient.SqlException || e is InvalidOperationException || e is TimeoutException) {
                Response.StatusCode = 503; Response.TrySkipIisCustomErrors = true;
                return Content("Không thể tải hồ sơ lúc này. Vui lòng thử lại sau.");
            }
        }
        [RequirePermission(Permissions.ProfileUpdate)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult UpdateProfile(UpdateProfileRequest request) {
            var name = ProfileService.NormalizeName(request == null ? null : request.FullName);
            if (name.Length == 0 || name.Length > 128 || name.Any(char.IsControl))
                ModelState.AddModelError("FullName", "Vui lòng nhập họ tên hợp lệ, tối đa 128 ký tự.");
            var service = new ProfileService(); var id = ((CustomerPrincipal)User).UserId;
            try {
                if (ModelState.IsValid) {
                    if (service.UpdateName(id, name)) TempData["ProfileSaved"] = true;
                    return RedirectToAction("Profile");
                }
                var profile = service.Get(id); if (profile == null) return RedirectToAction("Login");
                profile.FullName = request == null ? "" : request.FullName;
                return View("Profile", profile);
            } catch (Exception e) when (e is System.Data.SqlClient.SqlException || e is InvalidOperationException || e is TimeoutException) {
                ModelState.AddModelError("", "Không thể lưu hồ sơ hoặc thông tin đã thay đổi. Vui lòng thử lại.");
                try {
                    var profile = service.Get(id); if (profile == null) return RedirectToAction("Login");
                    profile.FullName = request == null ? "" : request.FullName; return View("Profile", profile);
                } catch (Exception inner) when (inner is System.Data.SqlClient.SqlException || inner is InvalidOperationException || inner is TimeoutException) {
                    return View("Profile", new ProfileViewModel { FullName = request == null ? "" : request.FullName });
                }
            }
        }

        [RequirePermission(Permissions.Addresses)]
        [HttpGet]
        public ActionResult AddressList() {
            try { return View(new AddressListViewModel { Items=new AddressService().List(((CustomerPrincipal)User).UserId) }); }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException) { Response.StatusCode=503; Response.TrySkipIisCustomErrors=true; return Content("Không thể tải địa chỉ lúc này. Vui lòng thử lại."); }
        }
        [RequirePermission(Permissions.Addresses)]
        [HttpGet]
        public ActionResult CreateAddress(bool fromCheckout=false) {
            return View("AddressForm", new AddressRequest { RecipientName=((CustomerPrincipal)User).DisplayName, FromCheckout=fromCheckout });
        }
        [RequirePermission(Permissions.Addresses)]
        [HttpGet]
        public ActionResult EditAddress(long id) {
            try {
                var a=new AddressService().Get(((CustomerPrincipal)User).UserId,id); if(a==null) return HttpNotFound();
                return View("AddressForm",new AddressRequest { AddressId=a.Id, Version=a.Version, RecipientName=a.Name, PhoneNumber=a.Phone, City=a.City, AddressLine1=a.Line, PostalCode=a.PostalCode, IsDefault=a.IsDefault });
            } catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException) { Response.StatusCode=503; Response.TrySkipIisCustomErrors=true; return Content("Không thể tải địa chỉ lúc này. Vui lòng thử lại."); }
        }
        [RequirePermission(Permissions.Addresses)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveAddress(AddressRequest request) {
            request=request ?? new AddressRequest();
            request.RecipientName=(request.RecipientName ?? "").Trim(); request.PhoneNumber=(request.PhoneNumber ?? "").Trim();
            request.City=(request.City ?? "").Trim(); request.Ward=(request.Ward ?? "").Trim(); request.AddressLine1=(request.AddressLine1 ?? "").Trim(); request.PostalCode=(request.PostalCode ?? "").Trim();
            var line=request.AddressLine1 + (request.Ward.Length>0 ? ", " + request.Ward : "");
            if(!AddressService.ValidText(request.RecipientName,128)) ModelState.AddModelError("RecipientName","Vui lòng nhập họ tên hợp lệ, tối đa 128 ký tự.");
            if(!AddressService.ValidPhone(request.PhoneNumber)) ModelState.AddModelError("PhoneNumber","Vui lòng nhập số điện thoại Việt Nam hợp lệ.");
            if(!AddressService.ValidText(request.City,100)) ModelState.AddModelError("City","Vui lòng nhập tỉnh hoặc thành phố hợp lệ.");
            if(!request.AddressId.HasValue && !AddressService.ValidText(request.Ward,100)) ModelState.AddModelError("Ward","Vui lòng nhập phường hoặc xã.");
            if(request.Ward.Length>0 && !AddressService.ValidText(request.Ward,100)) ModelState.AddModelError("Ward","Phường hoặc xã không hợp lệ.");
            if(!AddressService.ValidText(request.AddressLine1,255) || line.Length>255) ModelState.AddModelError("AddressLine1","Địa chỉ cùng phường/xã không được vượt quá 255 ký tự.");
            if(!AddressService.ValidPostal(request.PostalCode)) ModelState.AddModelError("PostalCode","Mã bưu chính phải gồm 5 hoặc 6 chữ số.");
            if(!ModelState.IsValid) return View("AddressForm",request);
            try {
                var id=new AddressService().Save(((CustomerPrincipal)User).UserId,request,line);
                if(request.FromCheckout && !request.AddressId.HasValue) { TempData["CheckoutSelectAddress"]=id; TempData["CheckoutNotice"]="Đã thêm địa chỉ. Vui lòng kiểm tra thông tin giao hàng."; return RedirectToAction("Index","Checkout"); }
                TempData["AddressNotice"]=request.AddressId.HasValue ? "Cập nhật địa chỉ thành công." : "Thêm địa chỉ thành công."; return RedirectToAction("AddressList");
            } catch(AddressException ex) { ModelState.AddModelError("",ex.Message); return View("AddressForm",request); }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Data.Linq.ChangeConflictException || ex is System.Transactions.TransactionException || ex is TimeoutException || ex is InvalidOperationException) { ModelState.AddModelError("","Không thể lưu địa chỉ lúc này. Vui lòng thử lại."); return View("AddressForm",request); }
        }
        [RequirePermission(Permissions.Addresses)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SetDefaultAddress(long id) {
            try { new AddressService().SetDefault(((CustomerPrincipal)User).UserId,id); TempData["AddressNotice"]="Đã đặt địa chỉ mặc định."; }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Data.Linq.ChangeConflictException || ex is System.Transactions.TransactionException || ex is TimeoutException || ex is InvalidOperationException) { TraceAddressFailure("set-default",ex); TempData["AddressError"]="Không thể đặt địa chỉ mặc định hoặc địa chỉ không còn tồn tại."; }
            return RedirectToAction("AddressList");
        }
        [RequirePermission(Permissions.Addresses)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteAddress(long id) {
            try { new AddressService().Delete(((CustomerPrincipal)User).UserId,id); TempData["AddressNotice"]="Xóa địa chỉ thành công."; }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Data.Linq.ChangeConflictException || ex is System.Transactions.TransactionException || ex is TimeoutException || ex is InvalidOperationException) { TraceAddressFailure("delete",ex); TempData["AddressError"]="Không thể xóa địa chỉ hoặc địa chỉ không còn tồn tại."; }
            return RedirectToAction("AddressList");
        }

        private static void TraceAddressFailure(string operation, Exception ex) {
            var sql=ex as System.Data.SqlClient.SqlException;
            System.Diagnostics.Trace.TraceWarning("Address operation {0} failed; type={1}; sqlNumber={2}.",operation,ex.GetType().Name,sql == null ? "none" : sql.Number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        private void ChangePasswordClock(ChangePasswordService service, long id) {
            var until = service.LockedUntil(id, Request.UserHostAddress ?? "");
            ViewBag.ChangePasswordUntil = until > DateTime.UtcNow ? until.ToString("o") : "";
            ViewBag.ChangePasswordServerUtc = DateTime.UtcNow.ToString("o");
        }
        [RequirePermission(Permissions.Password)]
        [HttpGet]
        public ActionResult ChangePassword() {
            ChangePasswordClock(new ChangePasswordService(), ((CustomerPrincipal)User).UserId);
            return View(new ChangePasswordViewModel());
        }
        [RequirePermission(Permissions.Password)]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(ChangePasswordViewModel model) {
            var id = ((CustomerPrincipal)User).UserId; var service = new ChangePasswordService();
            model = model ?? new ChangePasswordViewModel();
            if (!string.Equals(model.NewPassword, model.ConfirmPassword, StringComparison.Ordinal))
                ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
            if (ModelState.IsValid) {
                try {
                    var result = service.Change(id, Request.UserHostAddress ?? "", model.CurrentPassword, model.NewPassword);
                    if (result.Outcome == ChangePasswordOutcome.Success) {
                        AuthSessions.Revoke(HttpContext);
                        var delivered = await service.NotifyChangedAsync(result);
                        TempData["ChangePasswordCompleteUntil"] = DateTime.UtcNow.AddMinutes(2);
                        TempData["ChangePasswordMailSent"] = delivered;
                        return RedirectToAction("ChangePasswordSuccess");
                    }
                    switch (result.Outcome) {
                        case ChangePasswordOutcome.WrongPassword: ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không chính xác."); break;
                        case ChangePasswordOutcome.InvalidPassword: ModelState.AddModelError("NewPassword", "Mật khẩu mới chưa đáp ứng chính sách hoặc quá dễ đoán."); break;
                        case ChangePasswordOutcome.SamePassword: ModelState.AddModelError("NewPassword", "Mật khẩu mới phải khác mật khẩu hiện tại."); break;
                        case ChangePasswordOutcome.Locked: ModelState.AddModelError("", "Bạn đã nhập sai nhiều lần. Vui lòng chờ trước khi thử lại."); break;
                        case ChangePasswordOutcome.Limited: ModelState.AddModelError("", "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau."); break;
                        default: ModelState.AddModelError("", "Tài khoản hoặc mật khẩu đã thay đổi. Vui lòng đăng nhập lại và thử lại."); break;
                    }
                } catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TimeoutException) {
                    ModelState.AddModelError("", "Không thể cập nhật mật khẩu lúc này. Vui lòng thử lại.");
                }
            }
            ChangePasswordClock(service, id); return View(new ChangePasswordViewModel());
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult ChangePasswordSuccess() {
            NoCache(); var until = TempData.Peek("ChangePasswordCompleteUntil");
            if (!(until is DateTime) || (DateTime)until <= DateTime.UtcNow) return RedirectToAction("Login");
            ViewBag.ChangePasswordMailSent = TempData.Peek("ChangePasswordMailSent") is bool && (bool)TempData.Peek("ChangePasswordMailSent");
            return View();
        }

        private ActionResult RedirectAfterLogin(bool admin, string returnUrl)
        {
            if (admin) return RedirectToAction("Dashboard", "Dashboard");
            if (IsSafeCustomerUrl(returnUrl)) return Redirect(Url.Content(returnUrl));
            return RedirectToAction("Index", "Home");
        }

        private bool IsSafeCustomerUrl(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !Url.IsLocalUrl(value)) return false;
            var resolved = Url.Content(value);
            var path = resolved.Split('?')[0].Split('#')[0];
            if (path.IndexOf('\\') >= 0 || path.IndexOf('%') >= 0) return false;
            var app = (Request.ApplicationPath ?? "/").TrimEnd('/');
            if (!path.StartsWith(app + "/", StringComparison.OrdinalIgnoreCase)) return false;
            var relative = path.Substring(app.Length);
            if (relative.IndexOf("..", StringComparison.Ordinal) >= 0) return false;
            return relative == "/" || relative.Equals("/Home", StringComparison.OrdinalIgnoreCase) || relative.StartsWith("/Home/", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Book", StringComparison.OrdinalIgnoreCase) || relative.StartsWith("/Book/", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Checkout", StringComparison.OrdinalIgnoreCase) || relative.Equals("/Checkout/Index", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Account/Profile", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Account/AddressList", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Cart", StringComparison.OrdinalIgnoreCase) || relative.Equals("/Cart/Index", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Wishlist", StringComparison.OrdinalIgnoreCase) || relative.Equals("/Wishlist/Index", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Voucher", StringComparison.OrdinalIgnoreCase) || relative.Equals("/Voucher/Index", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/OrderHistory", StringComparison.OrdinalIgnoreCase) || relative.Equals("/OrderHistory/Index", StringComparison.OrdinalIgnoreCase)
                || relative.Equals("/Account/ChangePassword", StringComparison.OrdinalIgnoreCase);
        }

        private void SetRememberedEmail(string email, bool remember)
        {
            var cookie = new HttpCookie("bookstore_remember_email", remember ? HttpUtility.UrlEncode(email) : "") {
                HttpOnly = true, Secure = Request.IsSecureConnection, SameSite = SameSiteMode.Lax,
                Expires = remember ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddDays(-1),
                Path = Request.ApplicationPath == "/" ? "/" : Request.ApplicationPath
            };
            Response.Cookies.Add(cookie);
        }
        private static bool ValidEmail(string value) { try { var email = new MailAddress(value); return string.Equals(email.Address, value, StringComparison.OrdinalIgnoreCase); } catch (Exception ex) when (ex is FormatException || ex is ArgumentException) { return false; } }
        private void NoCache() { Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore(); }
    }
}
