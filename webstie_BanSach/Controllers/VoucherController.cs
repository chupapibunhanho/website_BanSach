using System;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Services;

namespace webstie_BanSach.Controllers {
    public sealed class VoucherController : Controller {
        protected override void OnActionExecuting(ActionExecutingContext context) {
            base.OnActionExecuting(context); Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
            var principal=User as CustomerPrincipal; var signed=principal!=null && principal.Identity.IsAuthenticated;
            if(signed && principal.IsInRole("CUSTOMER")) return;
            Response.SuppressFormsAuthenticationRedirect=true; Response.TrySkipIisCustomErrors=true;
            context.Result=!signed ? (ActionResult)RedirectToAction("Login","Account",new{returnUrl=Url.Action("Index","Voucher")}) : new HttpStatusCodeResult(403);
        }
        [HttpGet] public ActionResult Index() {
            try { return View(new VoucherService().List(long.Parse(User.Identity.Name),0)); }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TimeoutException) { Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải mã giảm giá lúc này. Vui lòng thử lại."); }
        }
    }
}
