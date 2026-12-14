using System;
using System.Web;
using System.Web.Mvc;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers {
    public sealed class VoucherController : Controller {
        [RequirePermission(Permissions.VoucherRead)]
        [HttpGet] public ActionResult Index() {
            try { return View(new VoucherService().List(((CustomerPrincipal)User).UserId,0)); }
            catch(Exception ex) when(ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException || ex is TimeoutException) { Response.StatusCode=503;Response.TrySkipIisCustomErrors=true;return Content("Không thể tải mã giảm giá lúc này. Vui lòng thử lại."); }
        }
    }
}
