using webstie_BanSach.Security.Rbac;
using System.Linq;
using System;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers {
    public sealed class VoucherController : Controller {
        protected override void OnActionExecuting(ActionExecutingContext context) {
            base.OnActionExecuting(context); Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
            var principal=User as CustomerPrincipal; var signed=principal!=null && principal.Identity.IsAuthenticated;
            if(signed && principal.IsInRole("CUSTOMER")) return;
            Response.SuppressFormsAuthenticationRedirect=true; Response.TrySkipIisCustomErrors=true;
            context.Result=!signed ? (ActionResult)RedirectToAction("Login","Account",new{returnUrl=Url.Action("Index","Voucher")}) : new HttpStatusCodeResult(403);
        }
        [RequirePermission(Permissions.VoucherRead)]
        [HttpGet] public ActionResult Index() {
            try { return View().WithFields(new ViewDataDictionary { { "Offers", new VoucherService().List(long.Parse(User.Identity.Name),0)?.Select(row => (Type: row.Type, Status: row.Status, Used: row.Used, AmountApplied: row.AmountApplied, Value: row.Value, OrderCode: row.OrderCode, Code: row.Code, Remaining: row.Remaining, RedeemedAtUtc: row.RedeemedAtUtc)).ToList() } }); }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TimeoutException) { Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải mã giảm giá lúc này. Vui lòng thử lại."); }
        }
    }
}
