using webstie_BanSach.Security.Rbac;
using webstie_BanSach.Infrastructure;
using System;
using System.Web;
using System.Web.Mvc;
using System.Threading.Tasks;
using webstie_BanSach.Security;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers {
    public sealed class OrderHistoryController : Controller {
        protected override void OnActionExecuting(ActionExecutingContext context) {
            base.OnActionExecuting(context); Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
            var principal=User as CustomerPrincipal; var signed=principal!=null && principal.Identity.IsAuthenticated;
            if(signed && principal.IsInRole("CUSTOMER")) return;
            Response.SuppressFormsAuthenticationRedirect=true; Response.TrySkipIisCustomErrors=true;
            context.Result=!signed ? (ActionResult)RedirectToAction("Login","Account",new {returnUrl=Url.Action("Index","OrderHistory")}) : new HttpStatusCodeResult(403);
        }
        [RequirePermission(Permissions.OrdersRead)]
        [HttpGet] public ActionResult Index(string q, string status, string period, string sort, int page=1) {
            if(!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try { return View().WithFields(CustomerDisplay.Fields(new OrderHistoryService().Get(long.Parse(User.Identity.Name),q,status,period,sort,page))); }
            catch(ArgumentException e) { Response.StatusCode=400; Response.TrySkipIisCustomErrors=true; return Content(e.Message); }
            catch(Exception e) when(e is System.Data.SqlClient.SqlException || e is InvalidOperationException || e is TimeoutException) { Response.StatusCode=503; Response.TrySkipIisCustomErrors=true; return Content("Không thể tải lịch sử đơn hàng lúc này. Vui lòng thử lại."); }
        }
        [RequirePermission(Permissions.OrdersRead)]
        [HttpGet] public ActionResult Details(long? id) {
            if(!ModelState.IsValid || !id.HasValue || id.Value<=0) return HttpNotFound();
            try { var model=new OrderDetailService().Get(long.Parse(User.Identity.Name),id.Value); return model==null ? (ActionResult)HttpNotFound() : View().WithFields(CustomerDisplay.Fields(model)); }
            catch(Exception e) when(e is System.Data.SqlClient.SqlException || e is InvalidOperationException || e is TimeoutException) { Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải chi tiết đơn hàng lúc này. Vui lòng thử lại."); }
        }
        [RequirePermission(Permissions.Reorder, Permissions.Cart)]
        [HttpPost,ValidateAntiForgeryToken] public ActionResult Reorder(long? id,long[] books) {
            if(!ModelState.IsValid || !id.HasValue || id.Value<=0) return new HttpStatusCodeResult(400);
            try {TempData["ReorderResults"]=new OrderDetailService().Reorder(long.Parse(User.Identity.Name),id.Value,books);}
            catch(InvalidOperationException ex) {TempData["ReorderError"]=ex.Message;}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Transactions.TransactionException || ex is TimeoutException) {TempData["ReorderError"]="Không thể hoàn tất thao tác. Vui lòng kiểm tra giỏ hàng trước khi thử lại.";}
            return RedirectToAction("Details",new {id});
        }
        [RequirePermission(Permissions.Cancel)]
        [HttpPost,ValidateAntiForgeryToken] public async Task<ActionResult> Cancel(long? id,string origin,string q,string status,string period,string sort,int page=1) {
            if(!ModelState.IsValid || !id.HasValue || id.Value<=0) return new HttpStatusCodeResult(400);
            try {
                var result=new OrderCancellationService().CancelCustomer(long.Parse(User.Identity.Name),id.Value);
                if(result.Cancelled) {
                    TempData["CancelNotice"]="Hủy đơn hàng thành công. Voucher đã dùng không được hoàn lại.";
                    try {await EmailService.SendOrderCancellationAsync(result.Email);} catch(Exception) {System.Diagnostics.Trace.TraceWarning("Không gửi được email thông báo hủy đơn."); TempData["CancelNotice"]="Đơn đã hủy thành công; không gửi được email thông báo. Voucher đã dùng không được hoàn lại.";}
                } else TempData["CancelNotice"]="Đơn hàng đã được hủy trước đó; không hoàn kho lại.";
            } catch(InvalidOperationException e) {TempData["CancelError"]=e.Message;}
            catch(Exception e) when(e is System.Data.SqlClient.SqlException || e is System.Transactions.TransactionException || e is TimeoutException) {TempData["CancelError"]="Không thể xác nhận trạng thái hủy. Vui lòng tải lại đơn trước khi thử lại.";}
            if(origin=="details") return RedirectToAction("Details",new {id});
            return RedirectToAction("Index",new {q,status,period,sort,page});
        }
    }
}
