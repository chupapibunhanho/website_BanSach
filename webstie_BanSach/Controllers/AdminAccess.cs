using System;
using System.Linq;
using System.Security.Cryptography;
using System.Transactions;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public static class Passwords
    {
        public static string Hash(string password)
        {
            using (var key = new Rfc2898DeriveBytes(password, 16, 600000, HashAlgorithmName.SHA256))
                return "pbkdf2:" + Convert.ToBase64String(key.Salt) + ":" + Convert.ToBase64String(key.GetBytes(32));
        }

        public static bool Matches(string password, string stored)
        {
            if (String.IsNullOrEmpty(password) || String.IsNullOrEmpty(stored)) return false;
            if (!stored.StartsWith("pbkdf2:", StringComparison.Ordinal)) return password == stored;
            var parts = stored.Split(':');
            if (parts.Length != 3) return false;
            using (var key = new Rfc2898DeriveBytes(password, Convert.FromBase64String(parts[1]), 600000, HashAlgorithmName.SHA256))
            {
                var expected = Convert.FromBase64String(parts[2]);
                var actual = key.GetBytes(32);
                if (expected.Length != actual.Length) return false;
                int diff = 0;
                for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
                return diff == 0;
            }
        }
    }

    public class AccountManagementController : Controller
    {
        [HttpGet]
        public ActionResult Login(bool expired = false, bool refresh = false)
        {
            Response.Cache.SetNoStore();
            if (Session["AdminId"] is long) return RedirectToAction("Dashboard", "Dashboard");
            if (expired) ViewBag.Error = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
            if (refresh) ViewBag.Error = "Biểu mẫu đã hết hiệu lực. Vui lòng thử lại.";
            return View("AdminLogin");
        }

        protected override void OnException(ExceptionContext context)
        {
            if (!(context.Exception is HttpAntiForgeryException))
            {
                base.OnException(context);
                return;
            }
            context.ExceptionHandled = true;
            context.Result = RedirectToAction("Login", new { refresh = true });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password)
        {
            Response.Cache.SetNoStore();
            email = (email ?? "").Trim();
            ViewBag.Email = email;
            if (email.Length == 0 || email.Length > 255 || String.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Vui lòng nhập email và mật khẩu.";
                return View("AdminLogin");
            }
            var key = "login:" + email.ToLowerInvariant();
            int attempts = (int?)HttpRuntime.Cache[key] ?? 0;
            if (attempts >= 5) ViewBag.Error = "Quá nhiều lần thử. Vui lòng thử lại sau 15 phút.";
            else
            {
                using (var db = new DatabaseDataContext())
                {
                    var user = db.Users
                        .Where(u => u.Email == email && u.IsActive && u.Role.RoleName == "ADMIN")
                        .Select(u => new { u.UserId, u.FullName, u.Password })
                        .FirstOrDefault();
                    if (user != null && Passwords.Matches(password, user.Password))
                    {
                        HttpRuntime.Cache.Remove(key);
                        Session.Clear();
                        Session["AdminId"] = user.UserId;
                        Session["AdminName"] = user.FullName;
                        return RedirectToAction("Dashboard", "Dashboard");
                    }
                }
                HttpRuntime.Cache.Insert(key, attempts + 1, null, DateTime.UtcNow.AddMinutes(15), System.Web.Caching.Cache.NoSlidingExpiration);
                ViewBag.Error = "Thông tin đăng nhập không đúng hoặc tài khoản không có quyền quản trị.";
            }
            return View("AdminLogin");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult LogOut()
        {
            Session.Clear();
            Session.Abandon();
            Response.Cookies.Add(new HttpCookie("ASP.NET_SessionId", "") {
                Expires = DateTime.UtcNow.AddDays(-1), HttpOnly = true, Path = "/"
            });
            return RedirectToAction("Login");
        }
    }

    public sealed class AdminAccess : ActionFilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext ctx)
        {
            if (ctx.Controller is HomeController || ctx.Controller is AccountManagementController) return;
            var http = ctx.HttpContext;
            http.Response.Cache.SetNoStore();
            long? id = http.Session["AdminId"] as long?;
            using (var db = new DatabaseDataContext())
            {
                if (!id.HasValue || !db.Users.Any(u => u.UserId == id.Value && u.IsActive && u.Role.RoleName == "ADMIN"))
                {
                    http.Session.Clear();
                    if (http.Request.IsAjaxRequest()) ctx.Result = new HttpStatusCodeResult(403);
                    else ctx.Result = new RedirectResult(new UrlHelper(ctx.RequestContext).Action("Login","AccountManagement",
                        new { expired = http.Request.Cookies["ASP.NET_SessionId"] != null }));
                    return;
                }
            }
            if (http.Request.HttpMethod == "POST")
            {
                try { AntiForgery.Validate(); }
                catch (HttpAntiForgeryException) { ctx.Result = new HttpStatusCodeResult(400); }
            }
        }

        public override void OnActionExecuting(ActionExecutingContext ctx)
        {
            if (ctx.HttpContext.Request.HttpMethod == "POST" && !(ctx.Controller is AccountManagementController)
                && !(ctx.Controller is HomeController) && !ctx.ActionDescriptor.ActionName.StartsWith("Get"))
                ctx.HttpContext.Items[typeof(AdminAccess)] = new TransactionScope(TransactionScopeOption.Required);
        }

        public override void OnActionExecuted(ActionExecutedContext ctx)
        {
            using (var tx = ctx.HttpContext.Items[typeof(AdminAccess)] as TransactionScope)
            {
                if (tx == null || ctx.Exception != null) return;
                var json = ctx.Result as JsonResult;
                var data = json == null ? null : json.Data;
                if (data == null || !Equals(data.GetType().GetProperty("ErrCode")?.GetValue(data), 1)) return;
                var form = ctx.HttpContext.Request.Form;
                var target = form.AllKeys.FirstOrDefault(k => k != null && (k == "id" || (k.StartsWith("txt_") && k.EndsWith("Id"))));
                using (var db = new DatabaseDataContext())
                    db.ExecuteCommand("INSERT dbo.AuditLog(ActorId,Operation,Target) VALUES({0},{1},{2})",
                        ctx.HttpContext.Session["AdminId"], ctx.RouteData.Values["controller"] + "." + ctx.ActionDescriptor.ActionName,
                        target == null ? "new" : form[target] ?? "");
                tx.Complete();
            }
        }
    }
}