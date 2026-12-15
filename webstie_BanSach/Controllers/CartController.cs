using webstie_BanSach.Security.Rbac;
using System;
using System.Linq;
using System.Data.SqlClient;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers
{
    public sealed class CartController : Controller
    {
        private readonly CartService service = new CartService();
        private long CurrentId { get { return long.Parse(User.Identity.Name); } }

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            var principal = User as CustomerPrincipal;
            long id;
            bool signedIn = principal != null && principal.Identity.IsAuthenticated && long.TryParse(principal.Identity.Name, out id);
            if (signedIn && principal.IsInRole("CUSTOMER")) return;
            Response.TrySkipIisCustomErrors = true;
            Response.SuppressFormsAuthenticationRedirect = true;
            if (!signedIn && !Request.IsAjaxRequest() && Request.HttpMethod == "GET" && context.ActionDescriptor.ActionName == "Index")
                context.Result = RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });
            else context.Result = new HttpStatusCodeResult(signedIn ? 403 : 401);
        }

        [RequirePermission(Permissions.Cart)]
        [HttpGet] public ActionResult Index() { var selected=Session["cart-voucher"] as VoucherSelection; ViewBag.CartVoucherCode=selected!=null && selected.UserId==CurrentId ? selected.Code : ""; return View().WithFields(new ViewDataDictionary { { "Lines", service.Get(CurrentId)?.Select(row => (Id: row.Id, Quantity: row.Quantity, BookId: row.BookId, Price: row.Price, Stock: row.Stock, Authors: row.Authors, Title: row.Title, CoverUrl: row.CoverUrl, Available: row.Available)).ToList() } }); }
        [RequirePermission(Permissions.Cart, JsonOnly = true)]
        [HttpGet] public ActionResult Summary() { return Json(new { count = service.Count(CurrentId) }, JsonRequestBehavior.AllowGet); }
        [RequirePermission(Permissions.Cart, JsonOnly = true)]
        [HttpGet] public ActionResult Items() { return Json(new { lines = service.Get(CurrentId) }, JsonRequestBehavior.AllowGet); }

        [RequirePermission(Permissions.Cart)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Add(long bookId, int quantity)
        {
            if (!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            try {
                service.Add(CurrentId, bookId, quantity);
                var lines = service.Get(CurrentId);
                return Json(new { success = true, count = lines.Sum(x => (long)x.Quantity), line = lines.First(x => x.BookId == bookId), added = quantity });
            } catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Cart)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Update(long itemId, int quantity)
        {
            if (!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            try { service.Update(CurrentId, itemId, quantity); return Snapshot(); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Cart)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(long[] ids)
        {
            if (!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            try { service.Remove(CurrentId, ids); return Snapshot(); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [RequirePermission(Permissions.Cart)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ValidateSelection(long[] ids)
        {
            if (!ModelState.IsValid || ids == null || ids.Length == 0 || ids.Length > 1000 || ids.Any(x => x <= 0))
                return Error("Danh sách sản phẩm không hợp lệ.");
            ids = ids.Distinct().ToArray();
            var lines = service.Get(CurrentId).Where(x => ids.Contains(x.Id)).ToList();
            if (lines.Count != ids.Length) throw new OwnedResourceNotFoundException();
            if (lines.Any(x => !x.Available || x.Quantity <= 0 || x.Quantity > x.Stock))
                return Error("Một số sản phẩm không còn hợp lệ. Vui lòng kiểm tra lại giỏ hàng.");
            return Json(new { success = true, lines, subtotal = lines.Sum(x => x.Price * x.Quantity), message = "Chức năng thanh toán chưa khả dụng." });
        }
        [RequirePermission(Permissions.Cart, Permissions.VoucherRead, Permissions.VoucherUse)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Voucher(string operation, long[] ids, string code) {
            if(!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            var selection=Session["cart-voucher"] as VoucherSelection;
            if(selection!=null && selection.UserId!=CurrentId) { Session.Remove("cart-voucher"); selection=null; }
            if(operation=="preview" && selection!=null && !string.Equals(selection.Code,code,StringComparison.OrdinalIgnoreCase)) return Error("Mã giảm giá đã thay đổi. Vui lòng tải lại giỏ hàng.");
            if(operation=="remove") { Session.Remove("cart-voucher"); return Json(new {success=true,code="",discount=0m}); }
            if(operation!="apply" && operation!="preview" && operation!="choices") return Error("Yêu cầu không hợp lệ.");
            if(operation=="apply" && string.IsNullOrWhiteSpace(code)) return Error("Vui lòng nhập mã giảm giá.");
            if(operation=="preview" && selection==null && !string.IsNullOrEmpty(code)) return Error("Mã giảm giá không còn được chọn. Vui lòng áp dụng lại.");
            if(ids==null || ids.Length==0) return Error("Vui lòng chọn ít nhất một sản phẩm để áp dụng mã giảm giá.");
            try {
                var quote=new CheckoutQuoteService().Cart(CurrentId,ids);
                var vouchers=new VoucherService();
                if(operation=="choices") return Json(new {success=true,subtotal=quote.Subtotal,choices=vouchers.List(CurrentId,quote.Subtotal)});
                if(operation=="apply" && !RegistrationOtp.Consume("voucher-apply",CurrentId.ToString(),Request.UserHostAddress ?? "",30)) return Error("Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.");
                var selectedCode=operation=="apply" ? code : selection==null?null:selection.Code;
                if(string.IsNullOrEmpty(selectedCode)) return Json(new {success=true,code="",discount=0m,subtotal=quote.Subtotal});
                var result=vouchers.Validate(CurrentId,selectedCode,quote.Subtotal);
                if(operation=="apply") Session["cart-voucher"]=new VoucherSelection {UserId=CurrentId,Code=result.Code};
                return Json(new {success=true,code=result.Code,discount=result.Discount,subtotal=quote.Subtotal});
            } catch(VoucherException ex) { if(operation=="preview")Session.Remove("cart-voucher"); return Error(ex.Message); }
            catch(InvalidOperationException ex) { return Error(ex.Message); }
        }
        private ActionResult Snapshot() { var lines = service.Get(CurrentId); return Json(new { success = true, count = lines.Sum(x => (long)x.Quantity), lines }); }
        private ActionResult Error(string message) { Response.StatusCode = 400; Response.TrySkipIisCustomErrors = true; return Json(new { success = false, message }); }
        protected override void OnException(ExceptionContext context)
        {
            if (context.Exception is SqlException || context.Exception is TransactionException || context.Exception is TimeoutException) {
                context.ExceptionHandled = true;
                Response.StatusCode = 503;
                Response.TrySkipIisCustomErrors = true;
                context.Result = Request.IsAjaxRequest()
                    ? (ActionResult)Json(new { success = false, message = "Không thể xử lý giỏ hàng lúc này. Vui lòng thử lại." })
                    : new HttpStatusCodeResult(503, "Cart temporarily unavailable");
                return;
            }
            base.OnException(context);
        }
    }
}
