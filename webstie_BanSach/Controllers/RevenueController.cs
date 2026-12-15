using webstie_BanSach.Security.Rbac;
using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class RevenueController : ManagementBase
    {
        [RequirePermission(Permissions.Revenue)]
        [HttpGet]
        public JsonResult GetList(AdminQuery filter) => ListCore(filter);

        private readonly Revenue_ctrl service = new Revenue_ctrl();
        protected override AdminList Business => service;

        [RequirePermission(Permissions.Revenue)]
        [HttpGet]
        public ActionResult Revenue() => Page("Doanh thu theo tháng", "Revenue", "revenue");

    }
}
