using System;
using System.Diagnostics;
using System.Web.Mvc;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers
{
    public class HomeController : Controller
    {
        private readonly HomeService _biz = new HomeService();

        [AllowAnonymous]
        [HttpGet]
        public ActionResult BestSellersPartial()
        {
            return PartialView("Partials/_BestSellersList", _biz.BestSellersPartial());
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult NewestPartial()
        {
            return PartialView("Partials/_NewestList", _biz.NewestPartial());
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult CategoriesPartial()
        {
            return PartialView("Partials/_CategoriesList", _biz.CategoriesPartial());
        }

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
#if DEBUG
            var watch = Stopwatch.StartNew();
#endif
            var banner = _biz.Index();
#if DEBUG
            watch.Stop();
            Response.AppendHeader("Server-Timing", "banner;dur=" + watch.Elapsed.TotalMilliseconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            foreach (var key in new[] { "banner_sql_candidates", "banner_sql_fresh", "banner_covers" })
                if (HttpContext.Items[key] != null) Response.AppendHeader("Server-Timing", key + ";dur=" + HttpContext.Items[key]);
            Response.AppendHeader("Server-Timing", "db_queries;desc=" + ((int?)(HttpContext.Items["home_db_queries"]) ?? 0));
#endif
            return View(banner);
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
