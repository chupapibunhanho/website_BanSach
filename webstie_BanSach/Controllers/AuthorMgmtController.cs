using webstie_BanSach.Security.Rbac;
using System;
using System.Web.Mvc;
using webstie_BanSach.Business;

namespace webstie_BanSach.Controllers
{
    [AdminAccess]
    public class AuthorMgmtController : Controller
    {
        private readonly AuthorMgmt_ctrl _biz = new AuthorMgmt_ctrl();

        [RequirePermission(Permissions.Authors)]
        [HttpGet]
        public ActionResult AuthorList() { return View(); }
        [RequirePermission(Permissions.Authors)]
        [HttpGet]
        public ActionResult AddAuthor() { return View(); }
        [RequirePermission(Permissions.Authors)]
        [HttpGet]
        public ActionResult UpdateAuthor(int? id) {
            if (!id.HasValue || id.Value <= 0) return RedirectToAction("AuthorList");
            ViewBag.AuthorId = id; return View(); }

        [RequirePermission(Permissions.Authors)]
        [HttpPost]
        public JsonResult GetAuthorList(string keyword, string status, int page = 1, string sortBy = "UpdatedAtUtc", string sortDir = "desc")
        {
            var result = _biz.GetPagedList(keyword, status, page, sortBy, sortDir);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Authors)]
        [HttpGet]
        public JsonResult GetAuthorInfo(int id)
        {
            var result = _biz.GetInfo(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Authors)]
        [HttpPost]
        public JsonResult Insert(string txt_AuthorName)
        {
            var result = _biz.Create(txt_AuthorName);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Authors)]
        [HttpPost]
        public JsonResult Update(int txt_AuthorId, string txt_AuthorName, bool chk_IsDeleted = false)
        {
            var result = _biz.Update(txt_AuthorId, txt_AuthorName, chk_IsDeleted);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Authors)]
        [HttpPost]
        public JsonResult Delete(int id)
        {
            var result = _biz.Delete(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }
    }
}
