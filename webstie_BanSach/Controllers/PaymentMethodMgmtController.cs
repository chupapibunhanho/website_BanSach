using webstie_BanSach.Security.Rbac;
using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class PaymentMethodMgmtController : ManagementBase
    {
        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public JsonResult GetList(AdminQuery filter) => ListCore(filter);

        private readonly PaymentMethodMgmt_ctrl service = new PaymentMethodMgmt_ctrl();
        protected override AdminList Business => service;

        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public ActionResult PaymentMethodList() => Page("Phương thức thanh toán", "PaymentMethodList", "payment-method", "PaymentMethod");
        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public ActionResult AddPaymentMethod() => UpdatePaymentMethod(0);
        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public ActionResult UpdatePaymentMethod(long? id) => Page("Phương thức thanh toán", "PaymentMethodList", "payment-method", "PaymentMethod", id);

        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public JsonResult GetInfo(long id) => Reply(() => service.Detail(id));

        [RequirePermission(Permissions.Payments)]
        [HttpPost]
        public JsonResult Save(long id, string code, string label, bool active)
            => Reply(() => service.Save(id, code, label, active));
    }
}
