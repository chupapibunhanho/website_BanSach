using webstie_BanSach.Security.Rbac;
using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class ReviewMgmtController : ManagementBase
    {
        [RequirePermission(Permissions.Reviews)]
        [HttpGet]
        public JsonResult GetList(AdminQuery filter) => ListCore(filter);

        private readonly ReviewMgmt_ctrl service = new ReviewMgmt_ctrl();
        protected override AdminList Business => service;

        [RequirePermission(Permissions.Reviews)]
        [HttpGet]
        public ActionResult ReviewList() => Page("Đánh giá", "ReviewList", "review");
        [RequirePermission(Permissions.Reviews)]
        [HttpPost]
        public JsonResult Save(long id, bool active) => Reply(() => service.Save(id, active));
    }
}
