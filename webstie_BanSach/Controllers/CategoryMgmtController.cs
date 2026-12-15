using webstie_BanSach.Security.Rbac;
using System;
using System.Web.Mvc;
using webstie_BanSach.Business;

namespace webstie_BanSach.Controllers
{
    [AdminAccess]
    public class CategoryMgmtController : Controller
    {
        private readonly CategoryMgmt_ctrl _categoryBusiness = new CategoryMgmt_ctrl();

        [RequirePermission(Permissions.Categories)]
        [HttpGet]
        public ActionResult CategoryList()
        {
            return View();
        }

        [RequirePermission(Permissions.Categories)]
        [HttpGet]
        public ActionResult AddCategory()
        {
            return View();
        }

        [RequirePermission(Permissions.Categories)]
        [HttpGet]
        public ActionResult UpdateCategory(int? id)
        {
            if (!id.HasValue || id.Value <= 0) return RedirectToAction("CategoryList");

            ViewBag.CategoryId = id;
            return View();
        }

        [RequirePermission(Permissions.Categories)]
        [HttpPost]
        public JsonResult GetCategoryList(string keyword, string status, int page = 1, string sortBy = "UpdatedAtUtc", string sortDir = "desc")
        {
            var result = _categoryBusiness.GetPagedList(keyword, status, page, sortBy, sortDir);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Categories)]
        [HttpGet]
        public JsonResult GetCategoryInfo(int id)
        {
            var result = _categoryBusiness.GetInfo(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Categories)]
        [HttpPost]
        public JsonResult Insert(string txt_CategoryCode, string txt_Name, int? parentId)
        {
            var result = _categoryBusiness.Create(txt_CategoryCode, txt_Name, parentId);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Categories)]
        [HttpPost]
        public JsonResult Update(int txt_CategoryId, string txt_CategoryCode, string txt_Name, bool chk_IsDeleted = false, int? parentId = null)
        {
            var result = _categoryBusiness.Update(txt_CategoryId, txt_CategoryCode, txt_Name, chk_IsDeleted, parentId);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Categories)]
        [HttpPost]
        public JsonResult Delete(int id)
        {
            var result = _categoryBusiness.Delete(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }
    }
}
