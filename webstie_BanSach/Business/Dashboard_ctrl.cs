using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public class Dashboard_ctrl
    {
        public class KpiDto
        {
            public int ProductCount { get; set; }
            public decimal Revenue { get; set; }
            public int OrderCount { get; set; }
            public int CustomerCount { get; set; }
        }

        public class RecentOrderDto
        {
            public long OrderId { get; set; }
            public string OrderCode { get; set; }
            public string BuyerName { get; set; }
            public string CreatedAt { get; set; }
            public decimal GrandTotal { get; set; }
            public string Status { get; set; }
        }

        public class StatItemDto
        {
            public string Name { get; set; }
            public int Value { get; set; }
            public int Percent { get; set; }
        }

        public class TopBookDto
        {
            public long BookId { get; set; }
            public string Title { get; set; }
            public string AuthorName { get; set; }
            public string CoverUrl { get; set; }
            public decimal Price { get; set; }
            public int Sold { get; set; }
            public int Percent { get; set; }
        }

        public class AlertItemDto
        {
            public long Id { get; set; }
            public string Name { get; set; }
            public int Stock { get; set; }
            public string Level { get; set; }
        }

        public class DashboardDto
        {
            public int RecentTotal { get; set; }
            public int StockTotal { get; set; }
            public List<string> Statuses { get; set; }
            public KpiDto Kpi { get; set; }
            public List<RecentOrderDto> RecentOrders { get; set; }
            public List<StatItemDto> TopCategories { get; set; }
            public List<TopBookDto> TopBooks { get; set; }
            public List<AlertItemDto> LowStockBooks { get; set; }
        }

        public FunctResult<DashboardDto> GetDashboard(string range, string keyword, string status, int page, int stockPage, string section)
        {
            var result = new FunctResult<DashboardDto>();
            try
            {
                var todayUtc = DateTime.UtcNow.AddHours(7).Date.AddHours(-7);
                DateTime fromUtc;
                DateTime? toUtcExclusive = todayUtc.AddDays(1);
                switch ((range ?? "30").Trim().ToLower())
                {
                    case "today":
                        fromUtc = todayUtc;
                        toUtcExclusive = todayUtc.AddDays(1);
                        break;
                    case "yesterday":
                        fromUtc = todayUtc.AddDays(-1);
                        toUtcExclusive = todayUtc;
                        break;
                    case "7":
                        fromUtc = todayUtc.AddDays(-6);
                        break;
                    case "90":
                        fromUtc = todayUtc.AddDays(-89);
                        break;
                    default:
                        fromUtc = todayUtc.AddDays(-29);
                        break;
                }

                using (var db = new DatabaseDataContext())
                {
                    var ordersInRange = db.Orders.Where(o => o.CreatedAtUtc >= fromUtc);
                    if (toUtcExclusive.HasValue)
                        ordersInRange = ordersInRange.Where(o => o.CreatedAtUtc < toUtcExclusive.Value);

                    var completed = ordersInRange.Where(o => o.StatusCode == "COMPLETED");
                    db.ObjectTrackingEnabled = false;
                    var data = new DashboardDto();
                    result.Data = data;
                    result.ErrCode = 1;
                    result.ErrDesc = "OK";
                    if (section == "stock")
                    {
                        LoadStock(db, data, stockPage);
                        return result;
                    }

                    var filtered = ordersInRange;
                    if (!string.IsNullOrWhiteSpace(keyword))
                        filtered = filtered.Where(o => o.OrderCode.Contains(keyword) || o.BuyerName.Contains(keyword));
                    if (!string.IsNullOrEmpty(status)) filtered = filtered.Where(o => o.StatusCode == status);
                    data.RecentTotal = filtered.Count();
                    page = Math.Max(1, Math.Min(page, (data.RecentTotal + 9) / 10));
                    var recentRaw = filtered
                        .OrderByDescending(o => o.CreatedAtUtc)
                        .ThenByDescending(o => o.OrderId)
                        .Skip((page - 1) * 10).Take(10)
                        .Select(o => new
                        {
                            o.OrderId,
                            o.OrderCode,
                            o.BuyerName,
                            o.CreatedAtUtc,
                            GrandTotal = o.GrandTotal,
                            o.StatusCode
                        })
                        .ToList();

                    data.RecentOrders = recentRaw.Select(o => new RecentOrderDto
                    {
                        OrderId = o.OrderId,
                        OrderCode = o.OrderCode,
                        BuyerName = o.BuyerName,
                        CreatedAt = o.CreatedAtUtc.AddHours(7).ToString("dd/MM/yyyy HH:mm"),
                        GrandTotal = o.GrandTotal ?? 0m,
                        Status = o.StatusCode
                    }).ToList();

                    if (section == "recent") return result;
                    data.Statuses = ordersInRange.Select(o => o.StatusCode).Distinct().ToList();
                    var stats = ordersInRange.GroupBy(o => 1).Select(g => new {
                        Total = g.Count(),
                        Revenue = g.Sum(o => o.StatusCode == "COMPLETED" ? o.GrandTotal : 0m),
                        Customers = g.Select(o => o.UserId.HasValue ? "u" + o.UserId.Value.ToString()
                            : (o.BuyerEmail == null || o.BuyerEmail.Trim() == "" ? null : "e" + o.BuyerEmail.Trim().ToLower()))
                            .Where(k => k != null).Distinct().Count()
                    }).SingleOrDefault();
                    data.Kpi = new KpiDto {
                        ProductCount = db.Books.Count(b => !b.IsDeleted),
                        Revenue = stats?.Revenue ?? 0m, OrderCount = stats?.Total ?? 0, CustomerCount = stats?.Customers ?? 0
                    };
                    var catStats = (from oi in db.OrderItems
                                    join o in completed on oi.OrderId equals o.OrderId
                                    join b in db.Books on oi.BookId equals b.BookId
                                    join c in db.Categories on b.CategoryId equals c.CategoryId
                                    where !b.IsDeleted && !c.IsDeleted
                                    group oi by new { c.CategoryId, c.Name } into g
                                    select new { g.Key.Name, Value = g.Sum(x => x.Quantity) })
                                    .OrderByDescending(x => x.Value)
                                    .Take(10)
                                    .ToList();

                    var maxCat = catStats.Any() ? catStats.Max(x => x.Value) : 0;
                    var topCategories = catStats.Select(x => new StatItemDto
                    {
                        Name = x.Name,
                        Value = x.Value,
                        Percent = maxCat > 0 ? (int)Math.Round(x.Value * 100.0 / maxCat) : 0
                    }).ToList();

                    // Aggregate before looking up authors so a co-authored book is counted only once.
                    var sales = from i in db.OrderItems
                                join o in completed on i.OrderId equals o.OrderId
                                group i by i.BookId into g
                                select new { BookId = g.Key, Sold = g.Sum(i => i.Quantity) };
                    var topBooks = (from s in sales
                                    join b in db.Books on s.BookId equals b.BookId
                                    where !b.IsDeleted
                                    orderby s.Sold descending, s.BookId
                                    select new TopBookDto {
                                        BookId = b.BookId, Title = b.Title, Price = b.Price, CoverUrl = b.CoverUrl, Sold = s.Sold,
                                        AuthorName = (from link in db.BookAuthors
                                                      join a in db.Authors on link.AuthorId equals a.AuthorId
                                                      where link.BookId == b.BookId select a.AuthorName).Min() ?? ""
                                    }).Take(10).ToList();
                    var maxSold = topBooks.FirstOrDefault()?.Sold ?? 0;
                    foreach (var book in topBooks)
                        book.Percent = maxSold > 0 ? (int)Math.Round(book.Sold * 100.0 / maxSold) : 0;

                    data.TopCategories = topCategories;
                    data.TopBooks = topBooks;
                    LoadStock(db, data, stockPage);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Dashboard {0}", ex.GetType().Name);
                result.ErrCode = -1;
                result.ErrDesc = "Lỗi khi tải dashboard. Vui lòng tải lại và thử lại.";
                result.Data = null;
            }
            return result;
        }
        private static void LoadStock(DatabaseDataContext db, DashboardDto data, int page)
        {
            int threshold;
            if (!int.TryParse(System.Configuration.ConfigurationManager.AppSettings["LowStockThreshold"], out threshold) || threshold < 1) threshold = 15;
            var query = db.Books
                .Where(b => !b.IsDeleted && b.Active && b.Stock < threshold);
            data.StockTotal = query.Count();
            page = Math.Max(1, Math.Min(page, (data.StockTotal + 4) / 5));
            var lowStockRaw = query
                .OrderBy(b => b.Stock)
                .ThenBy(b => b.Title).ThenBy(b => b.BookId).Skip((page - 1) * 5).Take(5)
                .Select(b => new { b.BookId, b.Title, b.Stock })
                .ToList();

            data.LowStockBooks = lowStockRaw.Select(b => new AlertItemDto
            {
                Id = b.BookId,
                Name = b.Title,
                Stock = b.Stock,
                Level = b.Stock <= 3 ? "danger" : (b.Stock < threshold ? "warning" : "info")
            }).ToList();
        }
    }
}
