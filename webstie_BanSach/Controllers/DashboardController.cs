using webstie_BanSach.Security.Rbac;
using System.Web.Mvc;
using webstie_BanSach.Business;

namespace webstie_BanSach.Controllers
{
    [AdminAccess]
    public class DashboardController : Controller
    {
        private readonly Dashboard_ctrl _biz = new Dashboard_ctrl();

        [RequirePermission(Permissions.Dashboard)]
        [HttpGet]
        public ActionResult Dashboard()
        {
            return View();
        }

        [RequirePermission(Permissions.Dashboard)]
        [HttpPost]
        public JsonResult GetDashboard(string range = "30", string days = null, string keyword = null,
            string status = null, int page = 1, int stockPage = 1, string section = null)
        {
            var value = !string.IsNullOrWhiteSpace(range) ? range : days;
            var result = _biz.GetDashboard(value, keyword, status, page, stockPage, section);
            return Json(result, JsonRequestBehavior.AllowGet);
        }
    }
}
