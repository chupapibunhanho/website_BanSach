using webstie_BanSach.Security.Rbac;
using System;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers {
    public sealed class ReviewController : Controller {
        protected override void OnActionExecuting(ActionExecutingContext context) {
            base.OnActionExecuting(context);Response.Cache.SetCacheability(HttpCacheability.NoCache);Response.Cache.SetNoStore();
            var principal=User as CustomerPrincipal;var signed=principal!=null && principal.Identity.IsAuthenticated;
            if(signed && principal.IsInRole("CUSTOMER"))return;
            Response.SuppressFormsAuthenticationRedirect=true;Response.TrySkipIisCustomErrors=true;
            context.Result=!signed ? (ActionResult)RedirectToAction("Login","Account",new {returnUrl=Url.Action("Details","Book",new {id=context.RouteData.Values["id"]})}) : new HttpStatusCodeResult(403);
        }
        [RequirePermission(Permissions.Review)]
        [HttpGet] public ActionResult Write(long? id) {
            if(!id.HasValue || id<=0)return HttpNotFound();
            try {var model=new ReviewService().Get(long.Parse(User.Identity.Name),id.Value);return model==null?(ActionResult)HttpNotFound():View().WithFields(CustomerDisplay.Fields(model));}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException){Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải biểu mẫu đánh giá. Vui lòng thử lại.");}
        }
        [RequirePermission(Permissions.Review)]
        [HttpPost,ValidateAntiForgeryToken] public ActionResult Write(long? id,int? rating,string title,string comment) {
            if(!id.HasValue || id<=0)return new HttpStatusCodeResult(400);
            var userId=long.Parse(User.Identity.Name);
            try {
                if(!ModelState.IsValid)throw new InvalidOperationException("Dữ liệu đánh giá không hợp lệ.");
                if(!RegistrationOtp.Consume("book-review",userId.ToString(),Request.UserHostAddress??"",30))throw new InvalidOperationException("Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.");
                new ReviewService().Create(userId,id.Value,rating??0,title,comment);TempData["ReviewNotice"]="Cảm ơn bạn đã đánh giá sản phẩm.";return RedirectToAction("Details","Book",new {id});
            } catch(System.Data.SqlClient.SqlException ex) when(ex.Number==2601 || ex.Number==2627) {ModelState.AddModelError("","Bạn đã có đánh giá cho sách này.");}
            catch(InvalidOperationException ex) {ModelState.AddModelError("",ex.Message);}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Transactions.TransactionException || ex is TimeoutException){ModelState.AddModelError("","Không thể lưu đánh giá lúc này. Vui lòng thử lại.");}
            try {var model=new ReviewService().Get(userId,id.Value);if(model==null)return HttpNotFound();model.Rating=rating??0;model.Title=title;model.Comment=comment;return View().WithFields(CustomerDisplay.Fields(model));}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException){Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải biểu mẫu đánh giá. Vui lòng thử lại.");}
        }
    }
}
