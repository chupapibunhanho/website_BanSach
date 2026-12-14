using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class CouponMgmtController : ManagementBase
    {
        private readonly CouponMgmt_ctrl service = new CouponMgmt_ctrl();
        protected override AdminList Business => service;

        public ActionResult CouponList() => Page("Mã giảm giá", "CouponList", "coupon", "Coupon");
        public ActionResult AddCoupon() => UpdateCoupon(0);
        public ActionResult UpdateCoupon(long? id) => Page("Mã giảm giá", "CouponList", "coupon", "Coupon", id);

        [HttpGet]
        public JsonResult GetInfo(long id) => Reply(() => service.Detail(id));

        [HttpPost]
        public JsonResult Save(long id, string code, string label, decimal amount, int? limit, bool active)
            => Reply(() => service.Save(id, code, label, amount, limit, active));
    }
}
