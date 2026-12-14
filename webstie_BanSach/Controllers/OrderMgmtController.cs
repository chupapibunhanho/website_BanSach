using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Security.Rbac;

namespace webstie_BanSach.Controllers
{
    [AdminAccess]
    public class OrderMgmtController : Controller
    {
        private readonly OrderMgmt_ctrl _biz = new OrderMgmt_ctrl();

        [RequirePermission(Permissions.Orders)]
        [HttpGet]
        public ActionResult OrderList()
        {
            return View();
        }

        [RequirePermission(Permissions.Orders)]
        [HttpGet]
        public ActionResult OrderDetail(long? id)
        {
            if (!id.HasValue || id.Value <= 0) return RedirectToAction("OrderList");

            ViewBag.OrderId = id;
            return View();
        }

        [RequirePermission(Permissions.Orders)]
        [HttpGet]
        public ActionResult UpdateOrder(long? id)
        {
            if (!id.HasValue || id.Value <= 0) return RedirectToAction("OrderList");

            ViewBag.OrderId = id;
            return View();
        }

        [RequirePermission(Permissions.Orders)]
        [HttpPost]
        public JsonResult GetOrderList(string keyword, string status, string paymentStatus, int page = 1, string sortBy = "CreatedAtUtc", string sortDir = "desc")
        {
            var result = _biz.GetPagedList(keyword, status, paymentStatus, page, sortBy, sortDir);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Orders)]
        [HttpGet]
        public JsonResult GetOrderInfo(long id)
        {
            var result = _biz.GetInfo(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Orders)]
        [HttpGet]
        public JsonResult GetPaymentMethods()
        {
            var result = _biz.GetPaymentMethods();
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Orders)]
        [HttpPost]
        public JsonResult Update(long txt_OrderId, string txt_StatusCode, string expectedStatus, string txt_CarrierName, string txt_TrackingNumber, string reason)
        {
            var result = _biz.Update(txt_OrderId, expectedStatus, txt_StatusCode, txt_CarrierName, txt_TrackingNumber, reason);
            return Json(result, JsonRequestBehavior.AllowGet);
        }
    }
}
