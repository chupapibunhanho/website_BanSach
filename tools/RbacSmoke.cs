// Compile against the built MVC application. No HTTP listener, login or database writes.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using webstie_BanSach.Controllers;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;
using webstie_BanSach.Business.Customer;

public static class RbacSmoke
{
    sealed class Cache : HttpCachePolicyBase
    {
        public override void SetCacheability(HttpCacheability value) { }
        public override void SetNoStore() { }
    }

    sealed class Response : HttpResponseBase
    {
        public override HttpCachePolicyBase Cache { get { return new Cache(); } }
        public override bool TrySkipIisCustomErrors { get; set; }
        public override bool SuppressFormsAuthenticationRedirect { get; set; }
        public override int StatusCode { get; set; }
    }

    sealed class Request : HttpRequestBase
    {
        public override string HttpMethod { get { return "POST"; } }
        public override string this[string name] { get { return "XMLHttpRequest"; } }
    }

    sealed class Context : HttpContextBase
    {
        readonly Response response = new Response();
        readonly Hashtable items = new Hashtable();
        public override IPrincipal User { get; set; }
        public override HttpResponseBase Response { get { return response; } }
        public override HttpRequestBase Request { get { return new Request(); } }
        public override IDictionary Items { get { return items; } }
    }

    sealed class ProbeController : Controller
    {
        public void Missing() { }
        [RequirePermission("unknown")]
        public void Unknown() { }
    }

    static readonly PermissionFilter Filter = new PermissionFilter(PermissionService.Default);
    static readonly Context Http = new Context();
    static readonly ControllerContext Controller = new ControllerContext(Http, new RouteData(), new ProbeController());

    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
    }

    static void Expect(ActionDescriptor action, string role, int expected)
    {
        Http.User = role == null ? (IPrincipal)new GenericPrincipal(new GenericIdentity(""), null)
            : new CustomerPrincipal(1, "Test", role);
        var context = new AuthorizationContext(Controller, action);
        Filter.OnAuthorization(context);
        int actual = context.Result == null ? 200 : ((HttpStatusCodeResult)context.Result).StatusCode;
        Check(actual == expected, action.ControllerDescriptor.ControllerName + "." + action.ActionName + " " + role);
    }

    public static void Main()
    {
        int count = 0, adminCount = 0, posts = 0;
        foreach (var type in typeof(AccountController).Assembly.GetTypes()
            .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract))
        {
            var controller = new ReflectedControllerDescriptor(type);
            bool admin = controller.IsDefined(typeof(AdminAccess), true);
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName && !m.IsDefined(typeof(NonActionAttribute), true)))
            {
                var action = new ReflectedActionDescriptor(method, method.Name, controller);
                bool shared = action.IsDefined(typeof(AllowAnonymousAttribute), false);
                bool guest = action.IsDefined(typeof(GuestOnlyAttribute), false);
                var rule = method.GetCustomAttribute<RequirePermissionAttribute>();
                bool post = action.IsDefined(typeof(HttpPostAttribute), false);
                Check(post != action.IsDefined(typeof(HttpGetAttribute), false), method.Name);
                Check(!post || admin || action.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), false), method.Name);
                Check((guest ? 1 : 0) + (shared ? 1 : 0) + (rule == null ? 0 : 1) == 1, method.Name);
                Check(!admin || rule != null, method.Name);
                Expect(action, "ADMIN", admin || shared ? 200 : 403);
                Expect(action, "CUSTOMER", !admin && !guest ? 200 : 403);
                Expect(action, null, shared || guest || (rule != null && rule.AllowGuest) ? 200 : 401);
                Expect(action, "INVALID", shared ? 200 : 403);
                count++;
                if (admin) adminCount++;
                if (post) posts++;
            }
        }
        foreach (string name in new[] { "Unknown", "Missing" })
        {
            var type = typeof(ProbeController);
            var action = new ReflectedActionDescriptor(type.GetMethod(name), name, new ReflectedControllerDescriptor(type));
            Expect(action, "ADMIN", 403);
            Expect(action, "CUSTOMER", 403);
        }
        Check(count > 0 && adminCount > 0 && posts > 0, "No actions");
        Check(!AuthSessions.Valid("missing", 1), "Missing session");
        var fake = new GenericPrincipal(new GenericIdentity("1"), new[] { "ADMIN" });
        Check(!PermissionService.Default.Can(fake, Permissions.Dashboard), "Untrusted principal");
        Check(!PermissionService.Default.Can(new CustomerPrincipal(0, "", "CUSTOMER"), Permissions.Cart), "Invalid id");
        var error = new ExceptionContext(Controller, new OwnedResourceNotFoundException());
        Filter.OnException(error);
        Check(error.ExceptionHandled && Http.Response.StatusCode == 404 && error.Result is JsonResult, "Ownership");
        // Empty scope, no SQL. A failed admin result must not complete the scope.
        var descriptor = new ReflectedActionDescriptor(typeof(BookMgmtController).GetMethod("Delete"),
            "Delete", new ReflectedControllerDescriptor(typeof(BookMgmtController)));
        var access = new AdminAccess();
        access.OnActionExecuting(new ActionExecutingContext(Controller, descriptor,
            new System.Collections.Generic.Dictionary<string, object>()));
        Check(Transaction.Current != null, "Missing scope");
        using (var transaction = Transaction.Current.Clone())
        {
            var result = new JsonResult { Data = new { ErrCode = 0 } };
            access.OnActionExecuted(new ActionExecutedContext(Controller, descriptor, false, null) { Result = result });
            Check(Transaction.Current == null && transaction.TransactionInformation.Status == TransactionStatus.Aborted, "Rollback");
        }
        Console.WriteLine("OK: {0} methods, {1} admin, {2} POST, 4 identities per method", count, adminCount, posts);
    }
}
