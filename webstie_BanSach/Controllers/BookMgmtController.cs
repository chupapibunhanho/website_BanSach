using webstie_BanSach.Security.Rbac;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using webstie_BanSach.Business;
using webstie_BanSach.Models;

namespace webstie_BanSach.Controllers
{
    [AdminAccess]
    public class BookMgmtController : Controller
    {
        private readonly BookMgmt_ctrl _bookBusiness = new BookMgmt_ctrl();

        [RequirePermission(Permissions.Books)]
        [HttpGet]
        public ActionResult BookList()
        {
            return View();
        }

        [RequirePermission(Permissions.Books)]
        [HttpGet]
        public ActionResult AddBook()
        {
            return View();
        }

        [RequirePermission(Permissions.Books)]
        [HttpGet]
        public ActionResult UpdateBook(long? id)
        {
            if (!id.HasValue || id.Value <= 0) return RedirectToAction("BookList");

            ViewBag.BookId = id;
            return View();
        }

        [RequirePermission(Permissions.Books)]
        [HttpPost]
        public JsonResult GetBookList(string keyword, int? categoryId, int? publisherId, string status, int page = 1, string sortBy = "UpdatedAtUtc", string sortDir = "desc")
        {
            var result = _bookBusiness.GetPagedList(keyword, categoryId, publisherId, status, page, sortBy, sortDir);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Books)]
        [HttpGet]
        public JsonResult GetDropdownData(bool includeAuthors = true)
        {
            var result = _bookBusiness.GetDropdownData(includeAuthors);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Books)]
        [HttpGet]
        public JsonResult GetBookInfo(long id)
        {
            var result = _bookBusiness.GetInfo(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Books)]
        [HttpPost]
        public JsonResult Insert(string txt_ISBN13, string txt_Title, decimal? txt_Price, int? txt_CategoryId, int? txt_PublisherId, int? txt_Stock, string txt_CoverUrl, string txt_Description, bool chk_Active = true, string txt_AuthorIds = null, decimal? coverPrice = null)
        {
            if (!ModelState.IsValid) return Json(new FunctResult<object> { ErrCode = (int)EnumErrCode.InvalidInput, ErrDesc = "Dữ liệu sách không hợp lệ." });
            var authorIds = ParseIds(txt_AuthorIds);
            var result = _bookBusiness.Create(txt_ISBN13, txt_Title, txt_Price, txt_CategoryId, txt_PublisherId, txt_Stock, txt_CoverUrl, txt_Description, chk_Active, authorIds, coverPrice);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Books)]
        [HttpPost]
        public JsonResult Update(long txt_BookId, string txt_ISBN13, string txt_Title, decimal? txt_Price, int? txt_CategoryId, int? txt_PublisherId, int? txt_Stock, string txt_CoverUrl, string txt_Description, bool chk_Active = true, bool chk_IsDeleted = false, string txt_AuthorIds = null, decimal? coverPrice = null, int? originalStock = null)
        {
            if (!ModelState.IsValid) return Json(new FunctResult<object> { ErrCode = (int)EnumErrCode.InvalidInput, ErrDesc = "Dữ liệu sách không hợp lệ." });
            var authorIds = ParseIds(txt_AuthorIds);
            var result = _bookBusiness.Update(txt_BookId, txt_ISBN13, txt_Title, txt_Price, txt_CategoryId, txt_PublisherId, txt_Stock, txt_CoverUrl, txt_Description, chk_Active, chk_IsDeleted, authorIds, coverPrice, originalStock);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Books)]
        [HttpPost]
        public JsonResult Delete(long id)
        {
            var result = _bookBusiness.Delete(id);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission(Permissions.Books)]
        [HttpPost]
        public JsonResult Upload(System.Web.HttpPostedFileBase cover)
        {
            var invalid = new FunctResult<object> { ErrCode = (int)EnumErrCode.InvalidInput, ErrDesc = "Chọn ảnh PNG hoặc JPEG tối đa 3 MB và 12 triệu điểm ảnh." };
            if (cover == null || cover.ContentLength <= 0 || cover.ContentLength > 3 * 1024 * 1024)
                return Json(invalid);
            try
            {
                using (var image = System.Drawing.Image.FromStream(cover.InputStream, false, true))
                {
                    var png = image.RawFormat.Guid == System.Drawing.Imaging.ImageFormat.Png.Guid;
                    if ((!png && image.RawFormat.Guid != System.Drawing.Imaging.ImageFormat.Jpeg.Guid)
                        || (long)image.Width * image.Height > 12000000) return Json(invalid);
                    const string folder = "~/Content/covers/";
                    System.IO.Directory.CreateDirectory(Server.MapPath(folder));
                    var path = folder + Guid.NewGuid().ToString("N") + (png ? ".png" : ".jpg");
                    image.Save(Server.MapPath(path), png ? System.Drawing.Imaging.ImageFormat.Png : System.Drawing.Imaging.ImageFormat.Jpeg);
                    return Json(new FunctResult<string> { ErrCode = 1, ErrDesc = "Đã tải ảnh", Data = Url.Content(path) });
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException ||
                ex is System.IO.IOException || ex is System.Runtime.InteropServices.ExternalException || ex is UnauthorizedAccessException)
            {
                return Json(invalid);
            }
        }

        private List<int> ParseIds(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<int>();
            return raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => { int v; return int.TryParse(s.Trim(), out v) ? v : 0; })
                .Where(v => v > 0).Distinct().ToList();
        }
    }
}
