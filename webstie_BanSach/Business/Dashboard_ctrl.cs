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
            public KpiDto Kpi { get; set; }
            public List<RecentOrderDto> RecentOrders { get; set; }
            public List<StatItemDto> TopCategories { get; set; }
            public List<TopBookDto> TopBooks { get; set; }
            public List<AlertItemDto> LowStockBooks { get; set; }
        }

        public FunctResult<DashboardDto> GetDashboard(string range)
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
                    const string kpiSql = @"
                        SELECT (SELECT COUNT(*) FROM Books WHERE IsDeleted=0) AS ProductCount,
                               COALESCE(SUM(CASE WHEN StatusCode='COMPLETED' THEN GrandTotal END),0) AS Revenue,
                               COUNT(*) AS OrderCount,
                               COUNT(DISTINCT UserId) +
                               COUNT(DISTINCT CASE WHEN UserId IS NULL
                                   THEN NULLIF(LOWER(LTRIM(RTRIM(BuyerEmail))), '') END) AS CustomerCount
                        FROM Orders
                        WHERE CreatedAtUtc >= {0}";
                    var kpi = toUtcExclusive.HasValue
                        ? db.ExecuteQuery<KpiDto>(kpiSql + " AND CreatedAtUtc < {1}", fromUtc, toUtcExclusive.Value).Single()
                        : db.ExecuteQuery<KpiDto>(kpiSql, fromUtc).Single();

                    var recentRaw = ordersInRange
                        .OrderByDescending(o => o.CreatedAtUtc)
                        .ThenByDescending(o => o.OrderId)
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

                    var recent = recentRaw.Select(o => new RecentOrderDto
                    {
                        OrderId = o.OrderId,
                        OrderCode = o.OrderCode,
                        BuyerName = o.BuyerName,
                        CreatedAt = o.CreatedAtUtc.AddHours(7).ToString("dd/MM/yyyy HH:mm"),
                        GrandTotal = o.GrandTotal ?? 0m,
                        Status = o.StatusCode
                    }).ToList();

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
                    const string topSql = @"
                        WITH Sales AS (
                            SELECT TOP (10) i.BookId, SUM(i.Quantity) AS Sold
                            FROM OrderItems i
                            JOIN Orders o ON o.OrderId = i.OrderId
                            JOIN Books b ON b.BookId = i.BookId
                            WHERE o.StatusCode = 'COMPLETED' AND b.IsDeleted = 0
                              AND o.CreatedAtUtc >= {0} AND o.CreatedAtUtc < {1}
                            GROUP BY i.BookId
                            ORDER BY Sold DESC, i.BookId
                        )
                        SELECT s.BookId, b.Title, b.Price, b.CoverUrl, s.Sold,
                            COALESCE((SELECT MIN(a.AuthorName) FROM BookAuthors ba
                                      JOIN Authors a ON a.AuthorId = ba.AuthorId
                                      WHERE ba.BookId = s.BookId), N'') AS AuthorName
                        FROM Sales s JOIN Books b ON s.BookId = b.BookId
                        ORDER BY s.Sold DESC, s.BookId";
                    var topBooks = db.ExecuteQuery<TopBookDto>(topSql, fromUtc,
                        toUtcExclusive ?? DateTime.MaxValue.Date).ToList();
                    var maxSold = topBooks.FirstOrDefault()?.Sold ?? 0;
                    foreach (var book in topBooks)
                        book.Percent = maxSold > 0 ? (int)Math.Round(book.Sold * 100.0 / maxSold) : 0;

                    int threshold;
                    if (!int.TryParse(System.Configuration.ConfigurationManager.AppSettings["LowStockThreshold"], out threshold) || threshold < 1) threshold = 15;
                    var lowStockRaw = db.Books
                        .Where(b => !b.IsDeleted && b.Active && b.Stock < threshold)
                        .OrderBy(b => b.Stock)
                        .ThenBy(b => b.Title)
                        .Select(b => new { b.BookId, b.Title, b.Stock })
                        .ToList();

                    var lowStock = lowStockRaw.Select(b => new AlertItemDto
                    {
                        Id = b.BookId,
                        Name = b.Title,
                        Stock = b.Stock,
                        Level = b.Stock <= 3 ? "danger" : (b.Stock < threshold ? "warning" : "info")
                    }).ToList();

                    result.ErrCode = 1;
                    result.ErrDesc = "OK";
                    result.Data = new DashboardDto
                    {
                        Kpi = kpi,
                        RecentOrders = recent,
                        TopCategories = topCategories,
                        TopBooks = topBooks,
                        LowStockBooks = lowStock
                    };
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
    }
}
