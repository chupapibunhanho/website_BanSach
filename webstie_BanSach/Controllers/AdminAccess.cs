using System;
using System.Linq;
using System.Transactions;
using System.Web.Helpers;
using System.Web.Mvc;
using webstie_BanSach.Models;
using webstie_BanSach.Business;

namespace webstie_BanSach.Controllers
{
    // Keep existing bookmarks working.
    public class AccountManagementController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Login() => RedirectToAction("Login", "Account");
    }
    public sealed class AdminAccess : ActionFilterAttribute, IAuthorizationFilter, IExceptionFilter
    {
        public void OnException(ExceptionContext ctx)
        {
            if (ctx.ExceptionHandled || !ctx.HttpContext.Request.IsAjaxRequest()) return;
            System.Diagnostics.Trace.TraceError("Admin AJAX {0}", ctx.Exception.GetType().Name);
            ctx.HttpContext.Response.StatusCode = 500;
            ctx.HttpContext.Response.TrySkipIisCustomErrors = true;
            ctx.Result = new JsonResult {
                Data = new FunctResult<object> { ErrCode = (int)EnumErrCode.InternalServerError,
                    ErrDesc = "Không thể xử lý yêu cầu. Vui lòng thử lại." },
                JsonRequestBehavior = JsonRequestBehavior.AllowGet
            };
            ctx.ExceptionHandled = true;
        }

        public void OnAuthorization(AuthorizationContext ctx)
        {
            var http = ctx.HttpContext;
            http.Response.Cache.SetNoStore();
            var admin = http.User as Security.CustomerPrincipal;
            if (admin == null || !admin.IsInRole("ADMIN"))
            {
                http.Response.TrySkipIisCustomErrors = true;
                http.Response.SuppressFormsAuthenticationRedirect = true;
                if (http.User.Identity.IsAuthenticated) ctx.Result = new HttpStatusCodeResult(403);
                else if (http.Request.IsAjaxRequest() || http.Request.HttpMethod != "GET") ctx.Result = new HttpStatusCodeResult(401);
                else ctx.Result = new RedirectResult(new UrlHelper(ctx.RequestContext).Action("Login", "Account"));
                return;
            }
            http.Session["AdminId"] = admin.UserId;
            http.Session["AdminName"] = admin.DisplayName;
            if (http.Request.HttpMethod == "POST")
            {
                try { AntiForgery.Validate(); }
                catch (HttpAntiForgeryException) { http.Response.TrySkipIisCustomErrors = true; ctx.Result = new HttpStatusCodeResult(400); return; }
                if (!ctx.ActionDescriptor.ActionName.StartsWith("Get") && !AdminAudit.Available)
                    ctx.Result = new JsonResult {
                        Data = new FunctResult<object> { ErrCode = (int)EnumErrCode.InternalServerError, ErrDesc = AdminAudit.Unavailable }
                    };
            }
        }

        public override void OnActionExecuting(ActionExecutingContext ctx)
        {
            if (!ctx.Controller.ViewData.ModelState.IsValid && ctx.HttpContext.Request.IsAjaxRequest())
            {
                ctx.Result = new JsonResult {
                    Data = new FunctResult<object> { ErrCode = (int)EnumErrCode.InvalidInput, ErrDesc = "Dữ liệu không hợp lệ." },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
                return;
            }
            if (ctx.HttpContext.Request.HttpMethod == "POST" && !ctx.ActionDescriptor.ActionName.StartsWith("Get"))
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
                var target = new[] { "id", "txt_OrderId", "txt_BookId", "txt_CategoryId", "txt_AuthorId", "txt_PublisherId" }
                    .FirstOrDefault(k => !String.IsNullOrEmpty(form[k]));
                AdminAudit.Record((long)ctx.HttpContext.Session["AdminId"],
                    ctx.RouteData.Values["controller"] + "." + ctx.ActionDescriptor.ActionName,
                    target == null || form[target] == "0" ? "new" : form[target]);
                tx.Complete();
            }
        }
    }
}
