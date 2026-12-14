using System;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers {
    public sealed class ReviewController : Controller {
        [RequirePermission(Permissions.Review)]
        [HttpGet] public ActionResult Write(long? id) {
            if(!id.HasValue || id<=0)return HttpNotFound();
            try {var model=new ReviewService().Get(((CustomerPrincipal)User).UserId,id.Value);return model==null?(ActionResult)HttpNotFound():View(model);}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException){Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải biểu mẫu đánh giá. Vui lòng thử lại.");}
        }
        [RequirePermission(Permissions.Review)]
        [HttpPost,ValidateAntiForgeryToken] public ActionResult Write(long? id,int? rating,string title,string comment) {
            if(!id.HasValue || id<=0)return new HttpStatusCodeResult(400);
            var userId=((CustomerPrincipal)User).UserId;
            try {
                if(!ModelState.IsValid)throw new InvalidOperationException("Dữ liệu đánh giá không hợp lệ.");
                if(!RegistrationOtp.Consume("book-review",userId.ToString(),Request.UserHostAddress??"",30))throw new InvalidOperationException("Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.");
                new ReviewService().Create(userId,id.Value,rating??0,title,comment);TempData["ReviewNotice"]="Cảm ơn bạn đã đánh giá sản phẩm.";return RedirectToAction("Details","Book",new {id});
            } catch(System.Data.SqlClient.SqlException ex) when(ex.Number==2601 || ex.Number==2627) {ModelState.AddModelError("","Bạn đã có đánh giá cho sách này.");}
            catch(InvalidOperationException ex) {ModelState.AddModelError("",ex.Message);}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is System.Transactions.TransactionException || ex is TimeoutException){ModelState.AddModelError("","Không thể lưu đánh giá lúc này. Vui lòng thử lại.");}
            try {var model=new ReviewService().Get(userId,id.Value);if(model==null)return HttpNotFound();model.Rating=rating??0;model.Title=title;model.Comment=comment;return View(model);}
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is TimeoutException || ex is InvalidOperationException){Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải biểu mẫu đánh giá. Vui lòng thử lại.");}
        }
    }
}
