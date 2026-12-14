using System;
using System.Linq;
using System.Data.SqlClient;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers
{
    public sealed class CartController : Controller
    {
        private readonly CartService service = new CartService();
        private long CurrentId { get { return ((CustomerPrincipal)User).UserId; } }

        [RequirePermission(Permissions.Cart)]
        [HttpGet] public ActionResult Index() { var selected=Session["cart-voucher"] as VoucherSelection; ViewBag.CartVoucherCode=selected!=null && selected.UserId==CurrentId ? selected.Code : ""; return View(service.Get(CurrentId)); }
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
                var cart = service.Snapshot(CurrentId);
                return Json(new { success = true, count = cart.Count, line = cart.Lines.First(x => x.BookId == bookId), added = quantity });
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
            if (!ModelState.IsValid) return Error("Danh sách sản phẩm không hợp lệ.");
            try
            {
                var selected = service.ValidateSelection(CurrentId, ids);
                return Json(new { success = true, lines = selected.Lines, subtotal = selected.Subtotal,
                    message = "Chức năng thanh toán chưa khả dụng." });
            }
            catch (ArgumentException ex) { return Error(ex.Message); }
        }
        [RequirePermission(Permissions.Cart, Permissions.VoucherRead, Permissions.VoucherUse)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Voucher(string operation, long[] ids, string code) {
            if(!ModelState.IsValid) return Error("Dữ liệu không hợp lệ.");
            var selection=Session["cart-voucher"] as VoucherSelection;
            if(selection!=null && selection.UserId!=CurrentId) { Session.Remove("cart-voucher"); selection=null; }
            if (operation == "remove")
            {
                Session.Remove("cart-voucher");
                return Json(new { success = true, code = "", discount = 0m });
            }
            try
            {
                var result = service.EvaluateVoucher(CurrentId, operation, ids, code, selection, Request.UserHostAddress);
                if (result.Choices != null)
                    return Json(new { success = true, subtotal = result.Subtotal, choices = result.Choices });
                if (operation == "apply")
                    Session["cart-voucher"] = new VoucherSelection { UserId = CurrentId, Code = result.Voucher.Code };
                return Json(new { success = true, code = result.Voucher?.Code ?? "",
                    discount = result.Voucher?.Discount ?? 0m, subtotal = result.Subtotal });
            } catch(VoucherException ex) { if(operation=="preview")Session.Remove("cart-voucher"); return Error(ex.Message); }
            catch(InvalidOperationException ex) { return Error(ex.Message); }
        }
        private ActionResult Snapshot()
        {
            var cart = service.Snapshot(CurrentId);
            return Json(new { success = true, count = cart.Count, lines = cart.Lines });
        }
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
