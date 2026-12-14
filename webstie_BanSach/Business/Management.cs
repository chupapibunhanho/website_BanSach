using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public class ManagementRow
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public string Label { get; set; }
        public bool Active { get; set; }
        public decimal Amount { get; set; }
        public int? Limit { get; set; }
        public int Used { get; set; }
        public int Stars { get; set; }
    }

    public class Management
    {
        public string Title, ListAction, AddAction, EditAction;
        public List<ManagementRow> Rows;
        public ManagementRow Selected;
        public string Keyword, Status, Kind, From, To;
        public int Total, PageNumber, PageCount;
    }

    [webstie_BanSach.Controllers.AdminAccess]
    public abstract class ManagementBase : Controller
    {
        protected ActionResult Page(string title, string list, string sql, string entity = null, long? id = null)
        {
            using (var db = new DatabaseDataContext())
            {
                var model = new Management { Title = title, ListAction = list };
                var args = new List<object>();
                string where = " WHERE 1=1";
                Action<string,object> filter = (condition,value) => {
                    where += " AND " + condition.Replace("?", "{" + args.Count + "}");
                    args.Add(value);
                };
                if (id.HasValue)
                    filter("Id=?", id.Value);
                else
                {
                    var query = Request.QueryString;
                    model.Keyword = (query["q"] ?? "").Trim();
                    model.Status = query["status"];
                    model.Kind = query["kind"];
                    if (list == "Revenue")
                    {
                        model.From = Month(query["from"]);
                        model.To = Month(query["to"]);
                        if ((!String.IsNullOrEmpty(query["from"]) && model.From == null) ||
                            (!String.IsNullOrEmpty(query["to"]) && model.To == null) ||
                            (model.From != null && model.To != null && String.CompareOrdinal(model.From, model.To) > 0))
                        {
                            ViewBag.FilterError = "Khoảng tháng không hợp lệ. Vui lòng kiểm tra tháng bắt đầu và kết thúc.";
                            where += " AND 1=0";
                        }
                        if (model.From != null) filter("Code>=?", model.From);
                        if (model.To != null) filter("Code<=?", model.To);
                        if (model.Keyword.Length > 0) filter("CHARINDEX(?,Code)>0", model.Keyword);
                    }
                    else
                    {
                        if (model.Keyword.Length > 0)
                            filter("CHARINDEX(?,CONCAT(Id,' ',Code,' ',Label) COLLATE Vietnamese_100_CI_AI)>0", model.Keyword);
                        if (model.Status == "1" || model.Status == "0")
                            filter("Active=?", model.Status == "1");
                        if (list == "CouponList" && (model.Kind == "PERCENT" || model.Kind == "AMOUNT"))
                            filter("Label=?", model.Kind);
                        int stars;
                        if (list == "ReviewList" && int.TryParse(model.Kind, out stars) && stars >= 1 && stars <= 5)
                            filter("Stars=?", stars);
                    }
                }
                var order = list == "Revenue" ? "Code DESC" : list == "PaymentMethodList" ? "Id" : "Id DESC";
                var source = " FROM (" + sql + ") AS items" + where;
                var select = "SELECT *" + source + " ORDER BY " + order;
                if (!id.HasValue)
                {
                    const int size = 10;
                    model.Total = db.ExecuteQuery<int>("SELECT COUNT(*)" + source, args.ToArray()).Single();
                    model.PageCount = Math.Max(1, (int)Math.Ceiling(model.Total / (double)size));
                    int requested;
                    int.TryParse(Request.QueryString["page"], out requested);
                    model.PageNumber = Math.Max(1, Math.Min(requested, model.PageCount));
                    select += " OFFSET {" + args.Count + "} ROWS FETCH NEXT " + size + " ROWS ONLY";
                    args.Add((model.PageNumber - 1) * size);
                }
                model.Rows = id == 0 || (!id.HasValue && model.Total == 0)
                    ? new List<ManagementRow>()
                    : db.ExecuteQuery<ManagementRow>(select, args.ToArray()).ToList();
                if (entity != null)
                {
                    model.AddAction = "Add" + entity;
                    model.EditAction = "Update" + entity;
                    if (id == 0) model.Selected = new ManagementRow { Active = true };
                    if (id > 0)
                    {
                        model.Selected = model.Rows.SingleOrDefault();
                        if (model.Selected == null) return HttpNotFound();
                    }
                }
                return View("Management", model);
            }
        }

        private static string Month(string value)
        {
            DateTime date;
            return DateTime.TryParseExact(value, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out date) ? value : null;
        }

        protected JsonResult Change(string sql, params object[] values)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    using (var db = new DatabaseDataContext())
                        if (db.ExecuteCommand(sql, values) == 1) return Json(new { ErrCode = 1 });
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    if (ex.Number != 2601 && ex.Number != 2627 && ex.Number != 547) throw;
                }
            }
            return Invalid();
        }

        protected JsonResult Invalid()
        {
            return Json(new { ErrCode = 0, Message = "Không thể lưu. Kiểm tra dữ liệu, mã trùng hoặc bản ghi đã thay đổi." });
        }
    }
}
