using System.Linq;
using System;
using System.Web.Mvc;
using webstie_BanSach.Security.Rbac;
using webstie_BanSach.Business.Customer;
using webstie_BanSach.Security;

namespace webstie_BanSach.Controllers
{
    public class BookController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Index(int? categoryId, int page = 1, string q = null, int? authorId = null, int? publisherId = null,
            decimal? minPrice = null, decimal? maxPrice = null, int? minRating = null, string stock = null, string sort = null)
        {
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try
            {
                var data = Book_ctrl.Index(categoryId, page, q, authorId, publisherId, minPrice, maxPrice, minRating, stock, sort);
                if (data == null) return HttpNotFound();
                if (Request.IsAjaxRequest()) return PartialView("_BookListContent").WithFields(CustomerDisplay.Fields(data));
                return View().WithFields(CustomerDisplay.Fields(data));
            }
            catch (ArgumentOutOfRangeException ex) when (ex.ParamName == "filter") { return new HttpStatusCodeResult(400); }
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult StockLevels(string ids)
        {
            var parts = (ids ?? "").Split(',');
            var keys = new long[parts.Length];
            if (parts.Length > 100) return new HttpStatusCodeResult(400);
            for (int i = 0; i < parts.Length; i++)
                if (!long.TryParse(parts[i], out keys[i]) || keys[i] <= 0)
                    return new HttpStatusCodeResult(400);

            Response.Cache.SetNoStore();
            return Json(new { ErrCode = 1, ErrDesc = "", Data = Book_ctrl.StockLevels(keys.Distinct().ToArray()) },
                JsonRequestBehavior.AllowGet);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Search(string q) => Json(Book_ctrl.Search(q, Url.Content), JsonRequestBehavior.AllowGet);

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Details(long id)
        {
            var customer = User as CustomerPrincipal;
            long? current = PermissionService.Default.Can(customer, Permissions.Review) ? (long?)customer.UserId : null;
            Response.Cache.SetNoStore();
            var data = Book_ctrl.Details(id, current, out var state);
            if (data == null) return HttpNotFound();
            ViewBag.HasReviewState = state != null;
            ViewBag.ReviewExisting = state?.Existing;
            ViewBag.ReviewHidden = state?.Hidden;
            ViewBag.ReviewEligible = state?.Eligible;
            ViewBag.ReviewOrdered = state?.Ordered;
            return View().WithFields(CustomerDisplay.Fields(data));
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Reviews(long id, int? rating = null, string sort = "newest", int page = 1)
        {
            if (!ModelState.IsValid || (rating.HasValue && (rating < 1 || rating > 5)) || (sort != "newest" && sort != "oldest" && sort != "highest" && sort != "lowest")) return new HttpStatusCodeResult(400);
            var data = Book_ctrl.Reviews(id, rating, sort, page);
            if (data == null) return HttpNotFound();
            return PartialView("_Reviews").WithFields(CustomerDisplay.Fields(data));
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Recent(string ids)
        {
            Response.Cache.SetNoStore();
            return PartialView("_BookSuggestions").WithFields(new ViewDataDictionary { { "Books", Book_ctrl.Recent(ids).Select(b => CustomerDisplay.Fields(b)).ToList() } });
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult QuickView(long id)
        {
            Response.Cache.SetNoStore();
            var data = Book_ctrl.QuickView(id);
            if (data == null) return HttpNotFound();
            return PartialView("_QuickView").WithFields(CustomerDisplay.Fields(data));
        }
    }
}
