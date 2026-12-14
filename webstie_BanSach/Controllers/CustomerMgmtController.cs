using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class CustomerMgmtController : ManagementBase
    {
        private readonly CustomerMgmt_ctrl service = new CustomerMgmt_ctrl();
        protected override AdminList Business => service;

        public ActionResult CustomerList() => Page("Khách hàng", "CustomerList", "customer");
        public ActionResult CustomerDetail(long? id) => ProfilePage(id, false);
        public ActionResult UpdateCustomer(long? id) => ProfilePage(id, true);
        private ActionResult ProfilePage(long? id, bool edit)
        {
            if (!id.HasValue || id <= 0)
            {
                TempData["CustomerHint"] = "Chọn khách hàng trong danh sách.";
                return RedirectToAction("CustomerList");
            }
            ViewBag.Edit = edit;
            return View("CustomerProfile", id.Value);
        }

        [HttpGet]
        public JsonResult GetProfile(long id, bool edit = false, int page = 1, int addressPage = 1)
            => Reply(() => service.Profile(id, edit, page, addressPage));

        [HttpPost]
        public JsonResult Update(long id, string email, string fullName, bool? active)
            => Reply(() => service.Update(id, email, fullName, active));

        [HttpPost]
        public JsonResult Delete(long id) => Reply(() => service.Delete(id));
    }
}
