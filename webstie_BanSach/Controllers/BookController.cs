using System;
using System.Linq;
using System.Web.Mvc;
using webstie_BanSach.Business.Customer;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;

namespace webstie_BanSach.Controllers
{
    public class BookController : Controller
    {
        private readonly BookService _biz = new BookService();

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Index(int? categoryId, int page = 1, string q = null, int? authorId = null, int? publisherId = null,
            decimal? minPrice = null, decimal? maxPrice = null, int? minRating = null, string stock = null, string sort = null)
        {
            if (!ModelState.IsValid || !_biz.TryList(out var model, categoryId, page, q, authorId,
                publisherId, minPrice, maxPrice, minRating, stock, sort))
                return new HttpStatusCodeResult(400);
            if (model == null) return HttpNotFound();
            if (Request.IsAjaxRequest()) return PartialView("_BookListContent", model);
            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Search(string q)
        {
            var result = _biz.Search(q).Select(b => new {
                id = b.Id, title = b.Title,
                cover = Url.Content(string.IsNullOrWhiteSpace(b.Cover) ? "~/Content/Images/default-book.jpg" : b.Cover),
                price = b.Price, authors = b.Authors
            }).ToList();
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Details(long id)
        {
            var reviewerId = PermissionService.Default.Can(User, Permissions.Review)
                ? ((CustomerPrincipal)User).UserId : (long?)null;
            var model = _biz.Details(id, reviewerId, out var state);
            if (model == null) return HttpNotFound();
            ViewBag.ReviewState = state;
            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Reviews(long id, int? rating = null, string sort = "newest", int page = 1)
        {
            if (!ModelState.IsValid || (rating.HasValue && (rating < 1 || rating > 5)) || (sort != "newest" && sort != "oldest" && sort != "highest" && sort != "lowest")) return new HttpStatusCodeResult(400);
            var model = _biz.Reviews(id, rating, sort, page);
            if (model == null) return HttpNotFound();
            return PartialView("_Reviews", model);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Recent(string ids)
        {
            Response.Cache.SetNoStore();
            return PartialView("_BookSuggestions", _biz.Recent(ids));
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult QuickView(long id)
        {
            var model = _biz.QuickView(id);
            if (model == null) return HttpNotFound();
            return PartialView("_QuickView", model);
        }
    }
}
