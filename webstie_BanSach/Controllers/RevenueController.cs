using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class RevenueController : ManagementBase
    {
        private readonly Revenue_ctrl service = new Revenue_ctrl();
        protected override AdminList Business => service;

        public ActionResult Revenue() => Page("Doanh thu theo tháng", "Revenue", "revenue");

    }
}
