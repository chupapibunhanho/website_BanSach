using System.Linq;
using System;
using System.Diagnostics;
using System.Web.Mvc;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers
{
    public class HomeController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public ActionResult BestSellersPartial() => PartialView("Partials/_BestSellersList").WithFields(new ViewDataDictionary { { "Books", Home_ctrl.BestSellers().Select(b => CustomerDisplay.Fields(b)).ToList() } });

        [AllowAnonymous]
        [HttpGet]
        public ActionResult NewestPartial() => PartialView("Partials/_NewestList").WithFields(new ViewDataDictionary { { "Books", Home_ctrl.Newest().Select(b => CustomerDisplay.Fields(b)).ToList() } });

        [AllowAnonymous]
        [HttpGet]
        public ActionResult CategoriesPartial() => PartialView("Partials/_CategoriesList").WithFields(new ViewDataDictionary { { "Categories", Home_ctrl.Categories()?.Select(row => (CategoryId: row.CategoryId, Name: row.Name)).ToList() } });

#if DEBUG
        protected override void OnResultExecuting(ResultExecutingContext context)
        {
            if (string.Equals((string)context.RouteData.Values["action"], "Index", StringComparison.OrdinalIgnoreCase))
                context.HttpContext.Items["home_view_watch"] = Stopwatch.StartNew();
            base.OnResultExecuting(context);
        }
        protected override void OnResultExecuted(ResultExecutedContext context)
        {
            var watch = context.HttpContext.Items["home_view_watch"] as Stopwatch;
            if (watch != null) { watch.Stop(); context.HttpContext.Response.AppendHeader("Server-Timing", "view;dur=" + watch.Elapsed.TotalMilliseconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)); }
            base.OnResultExecuted(context);
        }
#endif
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Index()
        {
            var watch = Stopwatch.StartNew();
            var banner = Home_ctrl.Banner();
            watch.Stop();
#if DEBUG
            Response.AppendHeader("Server-Timing", "banner;dur=" + watch.Elapsed.TotalMilliseconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            foreach (var key in new[] { "banner_sql_candidates", "banner_sql_fresh", "banner_covers" })
                if (HttpContext.Items[key] != null) Response.AppendHeader("Server-Timing", key + ";dur=" + HttpContext.Items[key]);
            Response.AppendHeader("Server-Timing", "db_queries;desc=" + ((int?)(HttpContext.Items["home_db_queries"]) ?? 0));
#endif
            return View().WithFields(new ViewDataDictionary { { "Banners", banner?.Select(row => (BookId: row.BookId, Title: row.Title, Description: row.Description, CoverUrl: row.CoverUrl)).ToList() } });
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }
    }
}
