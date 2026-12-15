using webstie_BanSach.Security.Rbac;
using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class CouponMgmtController : ManagementBase
    {
        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public JsonResult GetList(AdminQuery filter) => ListCore(filter);

        private readonly CouponMgmt_ctrl service = new CouponMgmt_ctrl();
        protected override AdminList Business => service;

        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public ActionResult CouponList() => Page("Mã giảm giá", "CouponList", "coupon", "Coupon");
        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public ActionResult AddCoupon() => UpdateCoupon(0);
        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public ActionResult UpdateCoupon(long? id) => Page("Mã giảm giá", "CouponList", "coupon", "Coupon", id);

        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public JsonResult GetInfo(long id) => Reply(() => service.Detail(id));

        [RequirePermission(Permissions.Coupons)]
        [HttpPost]
        public JsonResult Save(long id, string code, string label, decimal amount, int? limit, bool active)
            => Reply(() => service.Save(id, code, label, amount, limit, active));
    }
}
