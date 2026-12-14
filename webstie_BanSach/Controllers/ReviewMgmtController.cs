using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class ReviewMgmtController : ManagementBase
    {
        private readonly ReviewMgmt_ctrl service = new ReviewMgmt_ctrl();
        protected override AdminList Business => service;

        public ActionResult ReviewList() => Page("Đánh giá", "ReviewList", "review");
        [HttpPost]
        public JsonResult Save(long id, bool active) => Reply(() => service.Save(id, active));
    }
}
