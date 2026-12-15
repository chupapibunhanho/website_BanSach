using webstie_BanSach.Security.Rbac;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers {
    public sealed class WishlistController : Controller {
        private readonly WishlistService service=new WishlistService();
        private long CurrentId { get { return long.Parse(User.Identity.Name); } }
        protected override void OnActionExecuting(ActionExecutingContext context) {
            base.OnActionExecuting(context); Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
            var principal=User as CustomerPrincipal; bool signed=principal!=null && principal.Identity.IsAuthenticated;
            if(signed && principal.IsInRole("CUSTOMER")) return;
            Response.TrySkipIisCustomErrors=true; Response.SuppressFormsAuthenticationRedirect=true;
            if(!signed && !Request.IsAjaxRequest() && Request.HttpMethod=="GET" && context.ActionDescriptor.ActionName=="Index") context.Result=RedirectToAction("Login","Account",new{returnUrl=Url.Action("Index","Wishlist")});
            else context.Result=new HttpStatusCodeResult(signed?403:401);
        }
        [RequirePermission(Permissions.Wishlist)]
        [HttpGet] public ActionResult Index(string q=null,string sort="new",int page=1) {
            if(!ModelState.IsValid || (q ?? "").Length>200) return new HttpStatusCodeResult(400);
            return View().WithFields(CustomerDisplay.Fields(service.Get(CurrentId,q,sort,page)));
        }
        [RequirePermission(Permissions.Wishlist, JsonOnly = true)]
        [HttpGet] public ActionResult Status(long[] ids) {
            ids=ids ?? new long[0]; if(!ModelState.IsValid || ids.Length>200 || ids.Any(x=>x<=0)) return new HttpStatusCodeResult(400);
            var snapshot=service.Snapshot(CurrentId,ids.Distinct().ToArray());
            return Json(new {ids=snapshot.Where(x=>x.BookId.HasValue).Select(x=>x.BookId.Value).ToArray(),count=snapshot[0].Total,owner=WishlistService.OwnerKey(CurrentId)},JsonRequestBehavior.AllowGet);
        }
        [RequirePermission(Permissions.Wishlist)]
        [HttpPost,ValidateAntiForgeryToken] public ActionResult Set(long bookId,bool? wanted) {
            if(!ModelState.IsValid || !wanted.HasValue) return Error("Dữ liệu không hợp lệ.");
            try { service.Set(CurrentId,bookId,wanted.Value); return Json(new {success=true,bookId=bookId,wanted=wanted.Value,count=service.Count(CurrentId)}); }
            catch(InvalidOperationException) { return Error("Sách không khả dụng hoặc yêu cầu không hợp lệ."); }
        }
        [RequirePermission(Permissions.Wishlist)]
        [HttpPost,ValidateAntiForgeryToken] public ActionResult Remove(long[] ids) {
            if(!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            try { service.Remove(CurrentId,ids); return Json(new {success=true,count=service.Count(CurrentId)}); }
            catch(InvalidOperationException) { return Error("Danh sách yêu thích đã thay đổi. Vui lòng tải lại."); }
        }
        [RequirePermission(Permissions.Wishlist, Permissions.Cart)]
        [HttpPost,ValidateAntiForgeryToken] public ActionResult AddSelectedToCart(long[] ids) {
            if(!ModelState.IsValid || ids==null || ids.Length==0 || ids.Length>100 || ids.Any(x=>x<=0)) return Error("Danh sách sách không hợp lệ.");
            ids=ids.Distinct().ToArray(); if(service.Owned(CurrentId,ids).Length!=ids.Length) throw new OwnedResourceNotFoundException();
            var cart=new CartService(); var results=new System.Collections.Generic.List<object>();
            foreach(var id in ids) { try { cart.Add(CurrentId,id,1); results.Add(new {bookId=id,success=true,message="Đã thêm vào giỏ."}); }
                catch(InvalidOperationException) { results.Add(new {bookId=id,success=false,message="Sách không khả dụng hoặc số lượng vượt tồn kho."}); }
                catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Transactions.TransactionException || ex is TimeoutException) { results.Add(new {bookId=id,success=false,message="Lỗi xử lý; vui lòng kiểm tra giỏ hàng trước khi thử lại."}); } }
            return Json(new {success=true,results=results,count=cart.Count(CurrentId)});
        }
        private ActionResult Error(string message) { Response.StatusCode=400; Response.TrySkipIisCustomErrors=true; return Json(new {success=false,message=message}); }
        protected override void OnException(ExceptionContext context) {
            if(context.Exception is System.Data.SqlClient.SqlException || context.Exception is System.Transactions.TransactionException || context.Exception is TimeoutException) {
                context.ExceptionHandled=true; Response.StatusCode=503; Response.TrySkipIisCustomErrors=true;
                context.Result=Request.IsAjaxRequest()?(ActionResult)Json(new {success=false,message="Không thể xử lý yêu thích lúc này. Vui lòng thử lại."}):new HttpStatusCodeResult(503,"Wishlist temporarily unavailable"); return;
            } base.OnException(context);
        }
    }
}
