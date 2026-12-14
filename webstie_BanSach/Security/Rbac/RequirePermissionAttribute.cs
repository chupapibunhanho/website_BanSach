using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Controllers;

namespace webstie_BanSach.Security.Rbac
{
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class RequirePermissionAttribute : Attribute
    {
        public string[] Required { get; }
        public bool AllowGuest { get; set; }
        public bool JsonOnly { get; set; }

        public RequirePermissionAttribute(params string[] required) { Required = required; }
    }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class GuestOnlyAttribute : Attribute { }

    // Runs after authentication and before action-level anti-forgery validation.
    public sealed class PermissionFilter : IAuthorizationFilter, IExceptionFilter
    {
        private readonly IPermissionService permissions;
        public PermissionFilter(IPermissionService permissions) { this.permissions = permissions; }

        public void OnException(ExceptionContext context)
        {
            if (!(context.Exception is Business.Customer.OwnedResourceNotFoundException)) return;
            var http = context.HttpContext;
            http.Response.TrySkipIisCustomErrors = true;
            http.Response.StatusCode = 404;
            context.Result = http.Request.IsAjaxRequest()
                ? (ActionResult)new JsonResult {
                    Data = new { success = false, message = "Không tìm thấy dữ liệu." },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                }
                : new HttpNotFoundResult();
            context.ExceptionHandled = true;
        }

        public void OnAuthorization(AuthorizationContext context)
        {
            var action = context.ActionDescriptor;
            var http = context.HttpContext;
            var user = http.User;
            var signed = user?.Identity?.IsAuthenticated == true;
            var adminArea = action.ControllerDescriptor.IsDefined(typeof(AdminAccess), true);
            var rule = action.GetCustomAttributes(typeof(RequirePermissionAttribute), false)
                .Cast<RequirePermissionAttribute>().SingleOrDefault();
            if (!adminArea && rule == null && action.IsDefined(typeof(AllowAnonymousAttribute), false)) return;

            http.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            http.Response.Cache.SetNoStore();
            http.Response.TrySkipIisCustomErrors = true;
            http.Response.SuppressFormsAuthenticationRedirect = true;
            if (rule == null)
            {
                if (!adminArea && !signed && action.IsDefined(typeof(GuestOnlyAttribute), false)) return;
            }
            else if (rule.Required != null && rule.Required.Length > 0)
            {
                if (signed && rule.Required.All(p => permissions.Can(user, p))) return;
                if (!signed && !adminArea && rule.AllowGuest && rule.Required.Length == 1
                    && rule.Required[0] == Permissions.Checkout) return;
            }

            if (signed) context.Result = new HttpStatusCodeResult(403);
            else if (http.Request.HttpMethod != "GET" || http.Request.IsAjaxRequest() || rule?.JsonOnly == true)
                context.Result = new HttpStatusCodeResult(401);
            else
            {
                var url = new UrlHelper(context.RequestContext);
                context.Result = new RedirectResult(url.Action("Login", "Account",
                    new { returnUrl = LoginTarget(context, url) }));
            }
        }

        private static string LoginTarget(AuthorizationContext context, UrlHelper url)
        {
            var action = context.ActionDescriptor;
            var type = action.ControllerDescriptor.ControllerType;
            if (type == typeof(ReviewController))
                return url.Action("Details", "Book", new { id = context.RouteData.Values["id"] });
            if (type == typeof(OrderHistoryController)) return url.Action("Index", "OrderHistory");
            if (type == typeof(AccountController) && action.ActionName.EndsWith("Address", StringComparison.OrdinalIgnoreCase))
                return url.Action("AddressList", "Account");
            return context.HttpContext.Request.RawUrl;
        }
    }
}
