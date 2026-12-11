using System;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Services;

namespace webstie_BanSach.Controllers {
    public sealed class OrderHistoryController : Controller {
        protected override void OnActionExecuting(ActionExecutingContext context) {
            base.OnActionExecuting(context); Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
            var principal=User as CustomerPrincipal; var signed=principal!=null && principal.Identity.IsAuthenticated;
            if(signed && principal.IsInRole("CUSTOMER")) return;
            Response.SuppressFormsAuthenticationRedirect=true; Response.TrySkipIisCustomErrors=true;
            context.Result=!signed ? (ActionResult)RedirectToAction("Login","Account",new {returnUrl=Url.Action("Index","OrderHistory")}) : new HttpStatusCodeResult(403);
        }
        [HttpGet] public ActionResult Index(string q, string status, string period, string sort, int page=1) {
            if(!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try { return View(new OrderHistoryService().Get(long.Parse(User.Identity.Name),q,status,period,sort,page)); }
            catch(ArgumentException e) { Response.StatusCode=400; Response.TrySkipIisCustomErrors=true; return Content(e.Message); }
            catch(Exception e) when(e is System.Data.SqlClient.SqlException || e is InvalidOperationException || e is TimeoutException) { Response.StatusCode=503; Response.TrySkipIisCustomErrors=true; return Content("Không thể tải lịch sử đơn hàng lúc này. Vui lòng thử lại."); }
        }
    }
}
