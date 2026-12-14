using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    [AdminAccess]
    public abstract class ManagementBase : Controller
    {
        protected abstract AdminList Business { get; }
        protected ActionResult Page(string title, string list, string script, string entity = null, long? id = null)
        {
            var model = new Management { Title = title, ListAction = list, Script = script };
            if (entity != null)
            {
                model.AddAction = "Add" + entity;
                model.EditAction = "Update" + entity;
                if (id.HasValue) model.Selected = new ManagementRow { Id = id.Value, Active = true };
            }
            return View("Management", model);
        }

        [HttpGet]
        public JsonResult GetList(AdminQuery filter) => Reply(() => Business.List(filter));

        protected JsonResult Reply(System.Func<object> operation)
        {
            if (!ModelState.IsValid) return Invalid();
            try
            {
                var result = operation();
                if (result == null || result.Equals(false)) return Invalid();
                return Json(new FunctResult<object> { ErrCode = 1, ErrDesc = "Thành công", Data = result }, JsonRequestBehavior.AllowGet);
            }
            catch (System.ArgumentException) { return Invalid("Bộ lọc không hợp lệ. Kiểm tra lại dữ liệu và khoảng tháng."); }
            catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 2601 || ex.Number == 2627 || ex.Number == 547)
            {
                return Invalid("Dữ liệu trùng hoặc vi phạm ràng buộc.");
            }
            catch (System.Data.Linq.ChangeConflictException) { return Invalid(); }
        }

        protected JsonResult Invalid(string message = "Không thể xử lý. Kiểm tra dữ liệu hoặc bản ghi đã thay đổi.")
        {
            return Json(new FunctResult<object> { ErrCode = (int)EnumErrCode.InvalidInput, ErrDesc = message }, JsonRequestBehavior.AllowGet);
        }
    }
}
