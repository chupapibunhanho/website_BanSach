using System;
using System.Linq;
using System.Data.SqlClient;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Services;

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

        [HttpGet] public ActionResult Index() { return View(service.Get(CurrentId)); }
        [HttpGet] public ActionResult Summary() { return Json(new { count = service.Count(CurrentId) }, JsonRequestBehavior.AllowGet); }
        [HttpGet] public ActionResult Items() { return Json(new { lines = service.Get(CurrentId) }, JsonRequestBehavior.AllowGet); }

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
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Update(long itemId, int quantity)
        {
            if (!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            try { service.Update(CurrentId, itemId, quantity); return Snapshot(); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(long[] ids)
        {
            if (!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            try { service.Remove(CurrentId, ids); return Snapshot(); }
            catch (InvalidOperationException e) { return Error(e.Message); }
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ValidateSelection(long[] ids)
        {
            if (!ModelState.IsValid || ids == null || ids.Length == 0 || ids.Length > 1000 || ids.Any(x => x <= 0))
                return Error("Danh sách sản phẩm không hợp lệ.");
            ids = ids.Distinct().ToArray();
            var lines = service.Get(CurrentId).Where(x => ids.Contains(x.Id)).ToList();
            if (lines.Count != ids.Length || lines.Any(x => !x.Available || x.Quantity <= 0 || x.Quantity > x.Stock))
                return Error("Một số sản phẩm không còn hợp lệ. Vui lòng kiểm tra lại giỏ hàng.");
            return Json(new { success = true, lines, subtotal = lines.Sum(x => x.Price * x.Quantity), message = "Chức năng thanh toán chưa khả dụng." });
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
