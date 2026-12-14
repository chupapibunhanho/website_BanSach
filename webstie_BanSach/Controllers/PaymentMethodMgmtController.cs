using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    public class PaymentMethodMgmtController : ManagementBase
    {
        private readonly PaymentMethodMgmt_ctrl service = new PaymentMethodMgmt_ctrl();
        protected override AdminList Business => service;

        public ActionResult PaymentMethodList() => Page("Phương thức thanh toán", "PaymentMethodList", "payment-method", "PaymentMethod");
        public ActionResult AddPaymentMethod() => UpdatePaymentMethod(0);
        public ActionResult UpdatePaymentMethod(long? id) => Page("Phương thức thanh toán", "PaymentMethodList", "payment-method", "PaymentMethod", id);

        [HttpGet]
        public JsonResult GetInfo(long id) => Reply(() => service.Detail(id));

        [HttpPost]
        public JsonResult Save(long id, string code, string label, bool active)
            => Reply(() => service.Save(id, code, label, active));
    }
}
