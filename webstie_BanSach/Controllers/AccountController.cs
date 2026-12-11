using System;
using System.Linq;
using System.Net.Mail;
using System.Runtime.Caching;
using System.Text.RegularExpressions;
using System.Transactions;
using System.Threading.Tasks;
using webstie_BanSach.Services;
using System.Web;
using System.Web.Mvc;
using System.Web.SessionState;
using webstie_BanSach.Models;
using webstie_BanSach.Security;
using webstie_BanSach.ViewModels;

namespace webstie_BanSach.Controllers
{
    public class AccountController : Controller
    {
        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            var flow = Session == null ? null : Session["checkout-flow"] as CheckoutFlow;
            if (flow != null && !flow.UserId.HasValue && flow.ExpiresUtc > DateTime.UtcNow &&
                Session["checkout-login-intent"] is bool && (bool)Session["checkout-login-intent"])
                ViewBag.CheckoutReturnUrl = Url.Action("Index", "Checkout");
        }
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
            var ip = Request.UserHostAddress ?? "";
            lock (AuthSessions.AttemptLock(model.Email, ip))
            {
            var status = AuthSessions.Status(model.Email, ip);
            if (status.Locked) { ViewBag.LockedUntil = status.LockedUntilUtc.ToString("o"); return View(model); }
            try
            {
                using (var db = new DatabaseDataContext())
                {
                    var user = (from u in db.Users join role in db.Roles on u.RoleId equals role.RoleId
                                where u.Email == model.Email select new { u.UserId, u.Password, u.IsActive, role.RoleName }).FirstOrDefault();
                    var passwordMatches = PasswordHash.Verify(user == null ? "" : user.Password, model.Password);
                    var roleName = user == null ? "" : user.RoleName;
                    var allowed = string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase) || string.Equals(roleName, "CUSTOMER", StringComparison.OrdinalIgnoreCase);
                    if (user == null || !passwordMatches || !user.IsActive || !allowed)
                    {
                        var failed = AuthSessions.Failed(model.Email, ip);
                        if (failed.Locked) ViewBag.LockedUntil = failed.LockedUntilUtc.ToString("o");
                        else ModelState.AddModelError("", failed.Count % 5 == 4 ? "Email hoặc mật khẩu không chính xác. Bạn còn 1 lần thử trước khi bị khóa tạm thời." : "Email hoặc mật khẩu không chính xác.");
                        return View(model);
                    }
                    AuthSessions.Succeeded(model.Email, ip);
                    var checkoutFlow = Session["checkout-flow"] as CheckoutFlow;
                    var transferCheckout = string.Equals(roleName, "CUSTOMER", StringComparison.OrdinalIgnoreCase) &&
                        checkoutFlow != null && !checkoutFlow.UserId.HasValue && !checkoutFlow.OrderId.HasValue && checkoutFlow.ExpiresUtc > DateTime.UtcNow;
                    if (Session != null) { Session.Clear(); Session.Abandon(); var manager = new SessionIDManager(); manager.RemoveSessionID(System.Web.HttpContext.Current); var id = manager.CreateSessionID(System.Web.HttpContext.Current); manager.SaveSessionID(System.Web.HttpContext.Current, id, out _, out _); }
                    SetRememberedEmail(model.Email, model.RememberMe);
                    AuthSessions.Issue(HttpContext, user.UserId, model.RememberMe, user.Password, roleName);
                    if (transferCheckout) CheckoutHandoff.Issue(HttpContext, checkoutFlow, user.UserId);
                    return RedirectAfterLogin(string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase), model.ReturnUrl);
                }
            }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                ModelState.AddModelError("", "Không thể đăng nhập lúc này. Vui lòng thử lại sau."); return View(model);
            }
        }

        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult LoginStatus(string email)
        {
            NoCache(); email = (email ?? "").Trim();
            if (email.Length > 255 || !ValidEmail(email)) return Json(new { locked = false });
            var status = AuthSessions.Status(email, Request.UserHostAddress ?? "");
            return Json(new { locked = status.Locked, untilUtc = status.Locked ? status.LockedUntilUtc.ToString("o") : null, serverUtc = DateTime.UtcNow.ToString("o") });
        }
        private static readonly object RegistrationSync = new object();
        private static readonly MemoryCache RegistrationAttempts = new MemoryCache("RegistrationAttempts");
        private static bool RegistrationAllowed(string ip)
        {
            lock (RegistrationSync) {
                var key = ip ?? ""; var count = (int?)(RegistrationAttempts.Get(key)) ?? 0;
                if (count >= 10) return false;
                if (count == 0) RegistrationAttempts.Set(key, 1, DateTimeOffset.UtcNow.AddMinutes(15));
                else { var policy = new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(15) }; RegistrationAttempts.Set(key, count + 1, policy); }
                return true;
            }
        }

        [HttpGet]
        public ActionResult Register()
        {
            NoCache();
            if (User.Identity.IsAuthenticated) return RedirectAfterLogin(User.IsInRole("ADMIN"), null);
            return View(new RegisterViewModel { FullName = TempData["RegistrationEditName"] as string, Email = TempData["RegistrationEditEmail"] as string });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterViewModel model)
        {
            NoCache();
            if (User.Identity.IsAuthenticated) return RedirectAfterLogin(User.IsInRole("ADMIN"), null);
            model = model ?? new RegisterViewModel();
            model.FullName = (model.FullName ?? "").Trim(); model.Email = (model.Email ?? "").Trim().ToLowerInvariant();
            if (!RegistrationAllowed(Request.UserHostAddress)) { ModelState.AddModelError("", "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau."); return View(model); }
            if (model.FullName.Length == 0 || model.FullName.Length > 128) ModelState.AddModelError("FullName", "Vui lòng nhập họ tên tối đa 128 ký tự.");
            if (model.Email.Length == 0 || model.Email.Length > 255 || !ValidEmail(model.Email) || model.Email.Any(c => c > 127)) ModelState.AddModelError("Email", "Vui lòng nhập email hợp lệ.");
            if (!PasswordPolicy.IsValid(model.Password, model.Email, model.FullName)) ModelState.AddModelError("Password", "Mật khẩu cần 8–255 ký tự, gồm chữ hoa, chữ thường, chữ số, ký tự đặc biệt và không dùng mật khẩu phổ biến hoặc thông tin tài khoản.");
            if (string.IsNullOrEmpty(model.ConfirmPassword) || !string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal)) ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
            if (!model.AgreeTerms) ModelState.AddModelError("AgreeTerms", "Vui lòng đồng ý trước khi đăng ký.");
            if (!ModelState.IsValid) return View(model);
            try {
                using (var db = new DatabaseDataContext()) {
                    if (db.Users.Any(u => u.Email.ToLower() == model.Email)) { ModelState.AddModelError("Email", "Email này không thể sử dụng."); return View(model); }
                }
                var hash = PasswordHash.Create(model.Password);
                var pending = RegistrationOtp.Create(model.Email, model.FullName, hash, Request.UserHostAddress);
                if (pending == null) { ModelState.AddModelError("", "Hiện có quá nhiều yêu cầu. Vui lòng thử lại sau."); return View(model); }
                var error = await RegistrationOtp.SendAsync(pending, Request.UserHostAddress);
                if (error != null) { RegistrationOtp.Remove(pending); ModelState.AddModelError("", error); return View(model); }
                var previous = CurrentRegistration();
                if (previous != null) { await previous.Gate.WaitAsync(); try { RegistrationOtp.Remove(previous); } finally { previous.Gate.Release(); } }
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
        [HttpGet]
        public ActionResult VerifyRegistration()
        {
            NoCache(); var p = CurrentRegistration();
            if (p == null) { TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; ClearRegistrationCookie(); return RedirectToAction("Register"); }
            ViewBag.CodeAvailable = p.Mac != null && p.CodeExpiresUtc > DateTime.UtcNow; ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); ViewBag.CodeExpiresUtc = p.CodeExpiresUtc.ToString("o"); ViewBag.ResendUtc = p.ResendUtc.ToString("o"); ViewBag.ServerUtc = DateTime.UtcNow.ToString("o");
            return View();
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ResendRegistrationCode()
        {
            NoCache(); var p = CurrentRegistration();
            if (p == null) { TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; return RedirectToAction("Register"); }
            var error = await RegistrationOtp.SendAsync(p, Request.UserHostAddress);
            TempData["OtpMessage"] = error ?? "Đã gửi mã xác thực mới. Mã cũ không còn hiệu lực.";
            return RedirectToAction("VerifyRegistration");
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> EditRegistration()
        {
            NoCache(); var p = CurrentRegistration();
            if (p != null) { await p.Gate.WaitAsync(); try { if (RegistrationOtp.Get(p.Token) == p) { TempData["RegistrationEditName"] = p.FullName; TempData["RegistrationEditEmail"] = p.Email; RegistrationOtp.Remove(p); } else TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; } finally { p.Gate.Release(); } } else TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại.";
            ClearRegistrationCookie(); return RedirectToAction("Register");
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyRegistration(string code)
        {
            NoCache(); var p = CurrentRegistration();
            if (p == null) { TempData["RegistrationError"] = "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại."; return RedirectToAction("Register"); }
            await p.Gate.WaitAsync();
            try {
                var error = RegistrationOtp.CheckLocked(p, code, Request.UserHostAddress);
                if (error != null) { TempData["OtpMessage"] = error; TempData["OtpInvalid"] = true; return RedirectToAction("VerifyRegistration"); }
                try {
                    using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                    using (var db = new DatabaseDataContext()) {
                        if (db.Users.Any(u => u.Email.ToLower() == p.Email)) { RegistrationOtp.Remove(p); ClearRegistrationCookie(); TempData["RegistrationError"] = "Email này không thể sử dụng."; return RedirectToAction("Register"); }
                        var role = db.Roles.FirstOrDefault(r => r.RoleName == "CUSTOMER");
                        if (role == null) throw new InvalidOperationException();
                        db.Users.InsertOnSubmit(new webstie_BanSach.Models.User { FullName = p.FullName, Email = p.Email, Password = p.PasswordHash, RoleId = role.RoleId, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
                        db.SubmitChanges(); scope.Complete();
                    }
                    RegistrationOtp.Remove(p); ClearRegistrationCookie(); TempData["RegistrationSuccessName"] = p.FullName; TempData["RegistrationSuccessEmail"] = RegistrationOtp.Mask(p.Email); return RedirectToAction("RegistrationSuccess");
                } catch (System.Data.SqlClient.SqlException ex) {
                    if (ex.Number == 2601 || ex.Number == 2627) { RegistrationOtp.Remove(p); ClearRegistrationCookie(); TempData["RegistrationError"] = "Email này không thể sử dụng."; return RedirectToAction("Register"); }
                    TempData["OtpMessage"] = "Không thể hoàn tất đăng ký lúc này. Vui lòng thử lại."; return RedirectToAction("VerifyRegistration");
                } catch (Exception ex) when (ex is InvalidOperationException || ex is TransactionException) { TempData["OtpMessage"] = "Không thể hoàn tất đăng ký lúc này. Vui lòng thử lại."; return RedirectToAction("VerifyRegistration"); }
            } finally { p.Gate.Release(); }
        }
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
        private async Task RemoveResetAsync(PasswordResetSession p) { if (p == null) return; await p.Gate.WaitAsync(); try { PasswordResetOtp.Remove(p); } finally { p.Gate.Release(); } }
        private static async Task PadResetResponseAsync(System.Diagnostics.Stopwatch watch) { var delay = 2000 - (int)watch.ElapsedMilliseconds; if (delay > 0) await Task.Delay(delay); }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ForwardForgotPassword(string email)
        {
            NoCache();
            TempData["ForgotPasswordPrefill"] = email != null && email.Length <= 255 ? email : "";
            return RedirectToAction("ForgotPassword");
        }
        [HttpGet]
        public ActionResult ForgotPassword()
        {
            NoCache(); return View(new ForgotPasswordViewModel { Email = TempData["ForgotPasswordPrefill"] as string ?? "" });
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            NoCache(); var timer = System.Diagnostics.Stopwatch.StartNew(); model = model ?? new ForgotPasswordViewModel();
            model.Email = (model.Email ?? "").Trim().ToLowerInvariant();
            if (model.Email.Length == 0 || model.Email.Length > 255 || model.Email.Any(c => c > 127) || !ValidEmail(model.Email)) { ModelState.AddModelError("Email", "Vui lòng nhập email hợp lệ."); return View(model); }
            if (!RegistrationOtp.Consume("password-reset-start", model.Email, Request.UserHostAddress ?? "", 5)) { await PadResetResponseAsync(timer); TempData["ResetNotice"] = ResetMessage; return RedirectToAction("ForgotPassword"); }
            long? userId = null; int roleId = 0; string name = "bạn", fingerprint = null, deliveryEmail = null;
            try { using (var db = new DatabaseDataContext()) {
                var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId where u.Email == model.Email && u.IsActive && r.RoleName == "CUSTOMER" select new { u.UserId, u.RoleId, u.FullName, u.Email, u.Password }).FirstOrDefault();
                if (user != null) { userId = user.UserId; roleId = user.RoleId; name = user.FullName; deliveryEmail = user.Email; fingerprint = PasswordResetOtp.Fingerprint(user.Password); }
            } } catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException) { System.Diagnostics.Trace.TraceWarning("Password reset account lookup failed."); }
            await RemoveResetAsync(CurrentPasswordReset()); SetResetCookie(null);
            var p = PasswordResetOtp.Create(model.Email, deliveryEmail, name, userId, roleId, fingerprint);
            if (p == null) { await PadResetResponseAsync(timer); TempData["ResetNotice"] = ResetMessage; return RedirectToAction("ForgotPassword"); }
            await PasswordResetOtp.SendAsync(p, Request.UserHostAddress); await PadResetResponseAsync(timer);
            if (PasswordResetOtp.Get(p.Token) != p) { TempData["ResetNotice"] = ResetMessage; return RedirectToAction("ForgotPassword"); }
            SetResetCookie(p); TempData["ResetNotice"] = ResetMessage; return RedirectToAction("VerifyPasswordReset");
        }
        [HttpGet]
        public ActionResult VerifyPasswordReset()
        {
            NoCache(); var p = CurrentPasswordReset();
            if (p == null) { SetResetCookie(null); TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (p.Verified) { if (p.ResetUntilUtc > DateTime.UtcNow) return RedirectToAction("ResetPassword"); TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            ViewBag.ResetFlow = ResetFlow(p); ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); ViewBag.CodeAvailable = p.Mac != null && p.CodeExpiresUtc > DateTime.UtcNow;
            ViewBag.CodeExpiresUtc = p.CodeExpiresUtc.ToString("o"); ViewBag.ResendUtc = p.ResendUtc.ToString("o"); ViewBag.ServerUtc = DateTime.UtcNow.ToString("o"); return View();
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyPasswordReset(string code, string flow)
        {
            NoCache(); var p = CurrentPasswordReset();
            if (p == null) { TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!ValidResetFlow(p, flow)) { TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            await p.Gate.WaitAsync();
            try { var error = PasswordResetOtp.CheckLocked(p, code, Request.UserHostAddress); if (error != null) { TempData["ResetOtpError"] = error; return RedirectToAction("VerifyPasswordReset"); } return RedirectToAction("ResetPassword"); }
            finally { p.Gate.Release(); }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ResendPasswordReset(string flow)
        {
            NoCache(); var timer = System.Diagnostics.Stopwatch.StartNew(); var p = CurrentPasswordReset();
            if (p == null) { TempData["ResetNotice"] = "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!ValidResetFlow(p, flow)) { TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            var sendResult = await PasswordResetOtp.SendAsync(p, Request.UserHostAddress); await PadResetResponseAsync(timer);
            TempData["ResetNotice"] = sendResult == "wait" ? "Vui lòng đợi trước khi gửi lại mã." : sendResult == "limit" ? "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau." : ResetMessage; return RedirectToAction("VerifyPasswordReset");
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangeResetEmail(string flow)
        {
            NoCache(); var p = CurrentPasswordReset(); if (ValidResetFlow(p, flow)) { await RemoveResetAsync(p); SetResetCookie(null); } else TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword");
        }
        private string ResetFlow(PasswordResetSession p) { return RegistrationOtp.Key("password-reset-tab\n" + p.Token); }
        private bool ValidResetFlow(PasswordResetSession p, string flow) { return p != null && AuthSessions.FixedTimeEquals(ResetFlow(p), flow); }
        private bool ValidResetGrant(PasswordResetSession p) { return p != null && PasswordResetOtp.Get(p.Token) == p && p.Verified && p.UserId.HasValue && p.ResetUntilUtc > DateTime.UtcNow; }
        [HttpGet]
        public ActionResult ResetPassword()
        {
            NoCache(); var p = CurrentPasswordReset(); if (!ValidResetGrant(p)) { TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            ViewBag.ResetFlow = ResetFlow(p); ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); return View(new ResetPasswordViewModel());
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetPassword(ResetPasswordViewModel model, string flow)
        {
            NoCache(); var p = CurrentPasswordReset();
            if (p == null) { TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            if (!ValidResetFlow(p, flow)) { TempData["ResetNotice"] = "Phiên khôi phục đã thay đổi. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
            await p.Gate.WaitAsync();
            try {
                if (!ValidResetGrant(p)) { TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
                ViewBag.ResetFlow = ResetFlow(p); ViewBag.MaskedEmail = RegistrationOtp.Mask(p.Email); model = model ?? new ResetPasswordViewModel();
                if (string.IsNullOrEmpty(model.ConfirmPassword) || !string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal)) ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
                if (!ModelState.IsValid) return View(model);
                try {
                    using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                    using (var db = new DatabaseDataContext()) {
                        var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId where u.UserId == p.UserId.Value && u.IsActive && u.RoleId == p.RoleId && r.RoleName == "CUSTOMER" select new { u.UserId, u.Email, u.FullName, u.Password }).FirstOrDefault();
                        if (user == null || !string.Equals(user.Email, p.DeliveryEmail, StringComparison.OrdinalIgnoreCase) || !AuthSessions.FixedTimeEquals(PasswordResetOtp.Fingerprint(user.Password), p.PasswordFingerprint)) { PasswordResetOtp.Remove(p); SetResetCookie(null); TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
                        if (!PasswordPolicy.IsValid(model.Password, user.Email, user.FullName)) ModelState.AddModelError("Password", "Mật khẩu cần 8–255 ký tự, gồm chữ hoa, chữ thường, chữ số, ký tự đặc biệt và không dùng mật khẩu phổ biến hoặc thông tin tài khoản.");
                        else if (PasswordHash.Verify(user.Password, model.Password)) ModelState.AddModelError("Password", "Mật khẩu mới phải khác mật khẩu hiện tại.");
                        if (!ModelState.IsValid) return View(model);
                        var replacement = PasswordHash.Create(model.Password);
                        if (!ValidResetGrant(p)) { PasswordResetOtp.Remove(p); SetResetCookie(null); TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
                        var updated = db.ExecuteCommand("UPDATE dbo.Users SET Password={0} WHERE UserId={1} AND IsActive=1 AND RoleId={2} AND Email COLLATE Latin1_General_100_BIN2 = {4} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Email)=DATALENGTH(CONVERT(varchar(255),{4})) AND EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId=dbo.Users.RoleId AND r.RoleName='CUSTOMER') AND ((Password COLLATE Latin1_General_100_BIN2 = {3} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Password)=DATALENGTH({3})) OR (Password IS NULL AND {3} IS NULL))", replacement, p.UserId.Value, p.RoleId, user.Password, user.Email);
                        if (updated != 1 || !ValidResetGrant(p)) { PasswordResetOtp.Remove(p); SetResetCookie(null); TempData["ResetNotice"] = "Phiên khôi phục không còn hợp lệ. Vui lòng bắt đầu lại."; return RedirectToAction("ForgotPassword"); }
                        scope.Complete();
                    }
                    PasswordResetOtp.Remove(p); SetResetCookie(null); TempData["PasswordResetComplete"] = true;
                    try { await EmailService.SendPasswordChangedAsync(p.DeliveryEmail, p.FullName, DateTime.UtcNow); }
                    catch (Exception) { System.Diagnostics.Trace.TraceWarning("Password change notification delivery failed."); }
                    return RedirectToAction("PasswordResetSuccess");
                } catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TransactionException) { ModelState.AddModelError("", "Không thể cập nhật mật khẩu lúc này. Vui lòng thử lại."); return View(model); }
            } finally { p.Gate.Release(); }
        }
        [HttpGet]
        public ActionResult PasswordResetSuccess()
        {
            NoCache(); if (!(TempData.Peek("PasswordResetComplete") is bool) || !(bool)TempData.Peek("PasswordResetComplete")) return RedirectToAction("ForgotPassword"); return View();
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            NoCache(); AuthSessions.Revoke(HttpContext);
            if (Session != null) { Session.Clear(); Session.Abandon(); new SessionIDManager().RemoveSessionID(System.Web.HttpContext.Current); }
            return RedirectToAction("Index", "Home");
        }

        private ActionResult ProfileAccess(string returnAction = "Profile") {
            NoCache();
            if (User == null || !User.Identity.IsAuthenticated)
                return RedirectToAction("Login", new { returnUrl = Url.Action(returnAction, "Account") });
            if (!(User is CustomerPrincipal) || !User.IsInRole("CUSTOMER")) {
                Response.SuppressFormsAuthenticationRedirect = true; return new HttpStatusCodeResult(403);
            }
            return null;
        }
        [HttpGet]
        public new ActionResult Profile() {
            var denied = ProfileAccess(); if (denied != null) return denied;
            try {
                var profile = new ProfileService().Get(long.Parse(User.Identity.Name));
                if (profile == null) return RedirectToAction("Login");
                ViewBag.ProfileSaved = TempData["ProfileSaved"] is bool && (bool)TempData["ProfileSaved"];
                return View(profile);
            } catch (Exception e) when (e is System.Data.SqlClient.SqlException || e is InvalidOperationException || e is TimeoutException) {
                Response.StatusCode = 503; Response.TrySkipIisCustomErrors = true;
                return Content("Không thể tải hồ sơ lúc này. Vui lòng thử lại sau.");
            }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult UpdateProfile(UpdateProfileRequest request) {
            var denied = ProfileAccess(); if (denied != null) return denied;
            var name = ProfileService.NormalizeName(request == null ? null : request.FullName);
            if (name.Length == 0 || name.Length > 128 || name.Any(char.IsControl))
                ModelState.AddModelError("FullName", "Vui lòng nhập họ tên hợp lệ, tối đa 128 ký tự.");
            var service = new ProfileService(); var id = long.Parse(User.Identity.Name);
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

        [HttpGet]
        public ActionResult AddressList() {
            var denied=ProfileAccess("AddressList"); if(denied!=null) return denied;
            try { return View(new AddressListViewModel { Items=new AddressService().List(long.Parse(User.Identity.Name)) }); }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException) { Response.StatusCode=503; Response.TrySkipIisCustomErrors=true; return Content("Không thể tải địa chỉ lúc này. Vui lòng thử lại."); }
        }
        [HttpGet]
        public ActionResult CreateAddress(bool fromCheckout=false) {
            var denied=ProfileAccess("AddressList"); if(denied!=null) return denied;
            return View("AddressForm", new AddressRequest { RecipientName=((CustomerPrincipal)User).DisplayName, FromCheckout=fromCheckout });
        }
        [HttpGet]
        public ActionResult EditAddress(long id) {
            var denied=ProfileAccess("AddressList"); if(denied!=null) return denied;
            try {
                var a=new AddressService().Get(long.Parse(User.Identity.Name),id); if(a==null) return HttpNotFound();
                return View("AddressForm",new AddressRequest { AddressId=a.Id, Version=a.Version, RecipientName=a.Name, PhoneNumber=a.Phone, City=a.City, AddressLine1=a.Line, PostalCode=a.PostalCode, IsDefault=a.IsDefault });
            } catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException) { Response.StatusCode=503; Response.TrySkipIisCustomErrors=true; return Content("Không thể tải địa chỉ lúc này. Vui lòng thử lại."); }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveAddress(AddressRequest request) {
            var denied=ProfileAccess("AddressList"); if(denied!=null) return denied;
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
                var id=new AddressService().Save(long.Parse(User.Identity.Name),request,line);
                if(request.FromCheckout && !request.AddressId.HasValue) { TempData["CheckoutSelectAddress"]=id; TempData["CheckoutNotice"]="Đã thêm địa chỉ. Vui lòng kiểm tra thông tin giao hàng."; return RedirectToAction("Index","Checkout"); }
                TempData["AddressNotice"]=request.AddressId.HasValue ? "Cập nhật địa chỉ thành công." : "Thêm địa chỉ thành công."; return RedirectToAction("AddressList");
            } catch(AddressException ex) { ModelState.AddModelError("",ex.Message); return View("AddressForm",request); }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Data.Linq.ChangeConflictException || ex is System.Transactions.TransactionException || ex is TimeoutException || ex is InvalidOperationException) { ModelState.AddModelError("","Không thể lưu địa chỉ lúc này. Vui lòng thử lại."); return View("AddressForm",request); }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SetDefaultAddress(long id) {
            var denied=ProfileAccess("AddressList"); if(denied!=null) return denied;
            try { new AddressService().SetDefault(long.Parse(User.Identity.Name),id); TempData["AddressNotice"]="Đã đặt địa chỉ mặc định."; }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Data.Linq.ChangeConflictException || ex is System.Transactions.TransactionException || ex is TimeoutException || ex is InvalidOperationException) { TraceAddressFailure("set-default",ex); TempData["AddressError"]="Không thể đặt địa chỉ mặc định hoặc địa chỉ không còn tồn tại."; }
            return RedirectToAction("AddressList");
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteAddress(long id) {
            var denied=ProfileAccess("AddressList"); if(denied!=null) return denied;
            try { new AddressService().Delete(long.Parse(User.Identity.Name),id); TempData["AddressNotice"]="Xóa địa chỉ thành công."; }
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
        [HttpGet]
        public ActionResult ChangePassword() {
            var denied = ProfileAccess("ChangePassword"); if (denied != null) return denied;
            ChangePasswordClock(new ChangePasswordService(), long.Parse(User.Identity.Name));
            return View(new ChangePasswordViewModel());
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(ChangePasswordViewModel model) {
            var denied = ProfileAccess("ChangePassword"); if (denied != null) return denied;
            var id = long.Parse(User.Identity.Name); var service = new ChangePasswordService();
            model = model ?? new ChangePasswordViewModel();
            if (!string.Equals(model.NewPassword, model.ConfirmPassword, StringComparison.Ordinal))
                ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
            if (ModelState.IsValid) {
                try {
                    var result = service.Change(id, Request.UserHostAddress ?? "", model.CurrentPassword, model.NewPassword);
                    if (result.Outcome == ChangePasswordOutcome.Success) {
                        AuthSessions.Revoke(HttpContext);
                        var delivered = true;
                        try { await EmailService.SendChangePasswordNoticeAsync(result.Email, result.FullName, DateTime.UtcNow); }
                        catch (Exception) { delivered = false; System.Diagnostics.Trace.TraceWarning("Change password notification delivery failed."); }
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
