using System;
using System.Linq;
using System.Runtime.Caching;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Mvc.Filters;
using System.Web.Security;
using webstie_BanSach.Models;

namespace webstie_BanSach.Security
{
    public sealed class CustomerPrincipal : GenericPrincipal
    {
        public string DisplayName { get; private set; }
        public CustomerPrincipal(long id, string name, string role) : base(new GenericIdentity(id.ToString(), "Forms"), new[] { role }) { DisplayName = name; }
    }

    public static class AuthSessions
    {
        private static readonly object Sync = new object();
        private const string SessionPrefix = "auth:session:";
        private sealed class AuthState { public long UserId; public string PasswordDigest; public string RoleName; }
        private static readonly byte[] AuthKey = CreateAuthKey();
        private static byte[] CreateAuthKey() { var key = new byte[32]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(key); return key; }
        private static string PasswordDigest(string password) { using (var h = new HMACSHA256(AuthKey)) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(password ?? ""))); }
        private sealed class Attempt { public int Count; public DateTime LockedUntilUtc; }
        private static readonly MemoryCache Attempts = new MemoryCache("LoginAttempts");
        private static readonly object[] AttemptLocks = Enumerable.Range(0, 128).Select(_ => new object()).ToArray();
        private static string Digest(string value) { using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? ""))); }
        private static string IpKey(string ip) { return "ip:" + Digest(ip ?? ""); }
        private static string AttemptKey(string email, string ip) { return Digest((email ?? "").Trim().ToLowerInvariant() + "\n" + (ip ?? "")); }
        public static object AttemptLock(string email, string ip) { return AttemptLocks[(AttemptKey(email, ip).GetHashCode() & int.MaxValue) % AttemptLocks.Length]; }
        public sealed class AttemptStatus { public int Count; public DateTime LockedUntilUtc; public bool Locked { get { return LockedUntilUtc > DateTime.UtcNow; } } }
        public static AttemptStatus Status(string email, string ip) { lock (AttemptLock(email, ip)) { lock (Sync) { var state = Attempts.Get(AttemptKey(email, ip)) as Attempt; var ipState = Attempts.Get(IpKey(ip)) as Attempt; return new AttemptStatus { Count = state == null ? 0 : state.Count, LockedUntilUtc = ipState != null && (state == null || ipState.LockedUntilUtc > state.LockedUntilUtc) ? ipState.LockedUntilUtc : state == null ? DateTime.MinValue : state.LockedUntilUtc }; } } }
        public static AttemptStatus Failed(string email, string ip) {
            lock (AttemptLock(email, ip)) {
                var key = AttemptKey(email, ip); var now = DateTime.UtcNow; var state = Attempts.Get(key) as Attempt ?? new Attempt();
                if (state.LockedUntilUtc > now) return new AttemptStatus { Count = state.Count, LockedUntilUtc = state.LockedUntilUtc };
                lock (Sync) {
                    var ipKey = IpKey(ip); var ipState = Attempts.Get(ipKey) as Attempt ?? new Attempt();
                    ipState.Count++; if (ipState.Count >= 30) ipState.LockedUntilUtc = now.AddMinutes(5);
                    if (ipState.Count == 1 || ipState.Count >= 30) Attempts.Set(ipKey, ipState, new DateTimeOffset(now.AddMinutes(5)));
                }
                state.Count++;
                if (state.Count % 5 == 0) state.LockedUntilUtc = now.AddMinutes(state.Count == 5 ? 5 : state.Count == 10 ? 15 : 30);
                Attempts.Set(key, state, new DateTimeOffset(now.AddHours(24)));
                return new AttemptStatus { Count = state.Count, LockedUntilUtc = state.LockedUntilUtc };
            }
        }
        public static void Succeeded(string email, string ip) { lock (AttemptLock(email, ip)) Attempts.Remove(AttemptKey(email, ip)); }
        public static bool FixedTimeEquals(string left, string right) {
            var a = Encoding.UTF8.GetBytes(left ?? ""); var b = Encoding.UTF8.GetBytes(right ?? "");
            var diff = a.Length ^ b.Length; var max = Math.Max(a.Length, b.Length);
            for (var i = 0; i < max; i++) diff |= (i < a.Length ? a[i] : 0) ^ (i < b.Length ? b[i] : 0);
            return diff == 0 && a.Length > 0;
        }
        public static void Issue(HttpContextBase context, long userId, bool remember, string password, string roleName) {
            Revoke(context); var bytes = new byte[32]; using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            var nonce = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var now = DateTime.Now; var isAdmin = string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase); var expires = now.Add(remember && !isAdmin ? TimeSpan.FromDays(30) : TimeSpan.FromHours(8));
            HttpRuntime.Cache.Insert(SessionPrefix + nonce, new AuthState { UserId = userId, PasswordDigest = PasswordDigest(password), RoleName = roleName }, null, expires.ToUniversalTime(), System.Web.Caching.Cache.NoSlidingExpiration);
            var ticket = new FormsAuthenticationTicket(1, userId.ToString(), now, expires, remember, nonce, FormsAuthentication.FormsCookiePath);
            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket)) {
                HttpOnly = true, Secure = context.Request.IsSecureConnection, SameSite = SameSiteMode.Lax, Path = FormsAuthentication.FormsCookiePath
            };
            if (remember) cookie.Expires = expires;
            context.Response.Cookies.Add(cookie);
        }
        public static void Revoke(HttpContextBase context) {
            var cookie = context.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (cookie != null) { try { var ticket = FormsAuthentication.Decrypt(cookie.Value); if (ticket != null && !string.IsNullOrEmpty(ticket.UserData)) HttpRuntime.Cache.Remove(SessionPrefix + ticket.UserData); } catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is System.Security.Cryptography.CryptographicException || ex is HttpException) { } }
            FormsAuthentication.SignOut();
        }
        public static bool Valid(string nonce, long id) { var state = HttpRuntime.Cache[SessionPrefix + (nonce ?? "")] as AuthState; return state != null && state.UserId == id; }
        public static bool ValidAccount(string nonce, long id, string password, string roleName) { var state = HttpRuntime.Cache[SessionPrefix + (nonce ?? "")] as AuthState; return state != null && state.UserId == id && string.Equals(state.RoleName, roleName, StringComparison.OrdinalIgnoreCase) && FixedTimeEquals(state.PasswordDigest, PasswordDigest(password)); }
    }

    public sealed class CustomerAuthenticationFilter : IAuthenticationFilter
    {
        public void OnAuthentication(AuthenticationContext context) {
            IPrincipal principal = new GenericPrincipal(new GenericIdentity(""), new string[0]);
            var cookie = context.HttpContext.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (cookie != null) {
                try {
                    var ticket = FormsAuthentication.Decrypt(cookie.Value);
                    if (ticket != null && !ticket.Expired && long.TryParse(ticket.Name, out var id) && AuthSessions.Valid(ticket.UserData, id)) {
                        using (var db = new DatabaseDataContext()) {
                            var authWatch = System.Diagnostics.Stopwatch.StartNew();
                            var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId
                                        where u.UserId == id && u.IsActive select new { u.UserId, u.FullName, u.Password, r.RoleName }).FirstOrDefault();
                            authWatch.Stop();
#if DEBUG
                            context.HttpContext.Items["home_db_queries"] = ((int?)(context.HttpContext.Items["home_db_queries"]) ?? 0) + 1;
                            context.HttpContext.Response.AppendHeader("Server-Timing", "auth_sql;dur=" + authWatch.Elapsed.TotalMilliseconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
#endif
                            if (user != null && AuthSessions.ValidAccount(ticket.UserData, id, user.Password, user.RoleName) && (string.Equals(user.RoleName, "ADMIN", StringComparison.OrdinalIgnoreCase) || string.Equals(user.RoleName, "CUSTOMER", StringComparison.OrdinalIgnoreCase)))
                                principal = new CustomerPrincipal(user.UserId, user.FullName, user.RoleName.ToUpperInvariant());
                        }
                    }
                } catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is System.Security.Cryptography.CryptographicException || ex is HttpException || ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException) { }
            }
            context.Principal = principal; context.HttpContext.User = principal; Thread.CurrentPrincipal = principal;
        }
        public void OnAuthenticationChallenge(AuthenticationChallengeContext context) { }
    }

    public sealed class AntiForgeryErrorFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context) {
            if (!(context.Exception is HttpAntiForgeryException)) return;
            context.HttpContext.Response.TrySkipIisCustomErrors = true;
            context.Result = new HttpStatusCodeResult(400, "Invalid request");
            context.ExceptionHandled = true;
        }
    }

    public sealed class AdminAccessAttribute : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(HttpContextBase context) { return context.User != null && context.User.Identity.IsAuthenticated && context.User.IsInRole("ADMIN"); }
        public override void OnAuthorization(AuthorizationContext context) {
            base.OnAuthorization(context);
            context.HttpContext.Response.Cache.SetCacheability(HttpCacheability.NoCache); context.HttpContext.Response.Cache.SetNoStore();
            if (context.Result != null || !string.Equals(context.HttpContext.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase)) return;
            try { var cookie = context.HttpContext.Request.Cookies[AntiForgeryConfig.CookieName]; AntiForgery.Validate(cookie == null ? null : cookie.Value, context.HttpContext.Request.Headers["RequestVerificationToken"]); }
            catch (HttpAntiForgeryException) { context.HttpContext.Response.TrySkipIisCustomErrors = true; context.Result = new HttpStatusCodeResult(400); }
        }
        protected override void HandleUnauthorizedRequest(AuthorizationContext context) {
            var response = context.HttpContext.Response; response.TrySkipIisCustomErrors = true; response.SuppressFormsAuthenticationRedirect = true;
            if (context.HttpContext.User != null && context.HttpContext.User.Identity.IsAuthenticated) { context.Result = new HttpStatusCodeResult(403); return; }
            if (context.HttpContext.Request.IsAjaxRequest() || !string.Equals(context.HttpContext.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase)) { context.Result = new HttpStatusCodeResult(401); return; }
            var url = new UrlHelper(context.RequestContext); context.Result = new RedirectResult(url.Action("Login", "Account", new { returnUrl = context.HttpContext.Request.RawUrl }));
        }
    }
}
