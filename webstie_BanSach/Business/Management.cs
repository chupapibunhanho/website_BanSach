using System;
using System.Linq;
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
        public string Title, ListAction, AddAction, EditAction, Script;
        public ManagementRow Selected;
    }

    public class AdminQuery
    {
        public string Q { get; set; }
        public string Status { get; set; }
        public string Kind { get; set; }
        public string From { get; set; }
        public string To { get; set; }
        public string SortBy { get; set; }
        public string SortDir { get; set; }
        public int Page { get; set; }
    }

    public abstract class AdminList
    {
        protected abstract IQueryable<ManagementRow> Rows(DatabaseDataContext db, AdminQuery filter);
        protected virtual bool Monthly => false;
        protected string DefaultSort => Monthly ? "Code" : "Id";
        protected virtual bool DefaultAscending => false;

        public object List(AdminQuery filter)
        {
            using (var db = new DatabaseDataContext())
            {
                db.ObjectTrackingEnabled = false;
                var rows = Rows(db, filter);
                string keyword = (filter.Q ?? "").Trim();
                if (keyword.Length > 150) throw new ArgumentException();
                if (keyword.Length > 0)
                {
                    if (Monthly) rows = rows.Where(r => r.Code.Contains(keyword));
                    else rows = rows.Where(r => (r.Id.ToString() + " " + r.Code + " " + r.Label).Contains(keyword));
                }
                if (!Monthly && (filter.Status == "1" || filter.Status == "0"))
                    rows = rows.Where(r => r.Active == (filter.Status == "1"));

                var asc = filter.SortDir == "asc" || (filter.SortDir == null && DefaultAscending);
                IOrderedQueryable<ManagementRow> sorted;
                switch (filter.SortBy ?? DefaultSort)
                {
                    case "Code": sorted = asc ? rows.OrderBy(r => r.Code) : rows.OrderByDescending(r => r.Code); break;
                    case "Label": sorted = asc ? rows.OrderBy(r => r.Label) : rows.OrderByDescending(r => r.Label); break;
                    case "Active": sorted = asc ? rows.OrderBy(r => r.Active) : rows.OrderByDescending(r => r.Active); break;
                    case "Amount": sorted = asc ? rows.OrderBy(r => r.Amount) : rows.OrderByDescending(r => r.Amount); break;
                    case "Used": sorted = asc ? rows.OrderBy(r => r.Used) : rows.OrderByDescending(r => r.Used); break;
                    default: sorted = asc ? rows.OrderBy(r => r.Id) : rows.OrderByDescending(r => r.Id); break;
                }
                const int size = 10;
                int total = rows.Count();
                int pages = Math.Max(1, (total + size - 1) / size);
                int page = Math.Min(pages, Math.Max(1, filter.Page));
                sorted = Monthly ? sorted.ThenByDescending(r => r.Code) : sorted.ThenByDescending(r => r.Id);
                var items = sorted.Skip((page - 1) * size).Take(size).ToList();
                return new { Items = items, TotalRecords = total, Page = page, CurrentPage = page, PageSize = size, TotalPages = pages };
            }
        }

        public ManagementRow Detail(long id)
        {
            using (var db = new DatabaseDataContext())
                return Rows(db, new AdminQuery()).SingleOrDefault(x => x.Id == id);
        }
    }
}
