using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Web;
using webstie_BanSach.ViewModels;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    internal static class CustomerCache
    {
        private static readonly object Sync = new object();

        private static T GetOrCreate<T>(string key, int seconds, Func<T> factory) where T : class
        {
            var value = HttpRuntime.Cache[key] as T;
            if (value != null) return value;
            lock (Sync)
            {
                value = HttpRuntime.Cache[key] as T;
                if (value != null) return value;
                value = factory();
                HttpRuntime.Cache.Insert(key, value, null, DateTime.UtcNow.AddSeconds(seconds), System.Web.Caching.Cache.NoSlidingExpiration);
                return value;
            }
        }

        internal static List<Category> Categories(DatabaseDataContext db, bool refresh = false)
        {
            const string key = "customer:categories:v1";
            if (refresh) HttpRuntime.Cache.Remove(key);
            return GetOrCreate(key, 60, () => db.Categories.Where(c => !c.IsDeleted).OrderBy(c => c.Name)
                .Select(c => new { c.CategoryId, c.Name, c.CategoryCode }).ToList()
                .Select(c => new Category { CategoryId = c.CategoryId, Name = c.Name, CategoryCode = c.CategoryCode }).ToList());
        }

        internal static List<long> TopBookIds(DatabaseDataContext db)
        {
            return GetOrCreate("customer:top-books:v1", 120, () =>
                (from item in db.OrderItems
                 join order in db.Orders on item.OrderId equals order.OrderId
                 join book in db.Books on item.BookId equals book.BookId
                 where order.StatusCode == "COMPLETED" && book.Active && !book.IsDeleted
                 group item by item.BookId into items
                 let total = items.Sum(x => (long)x.Quantity)
                 orderby total descending, items.Key descending
                 select items.Key).Take(10).ToList());
        }

        internal static List<BookFilterOption> Authors(DatabaseDataContext db)
        {
            return GetOrCreate("customer:authors:v1", 60, () => db.Authors.Where(a => !a.IsDeleted).OrderBy(a => a.AuthorName)
                .Select(a => new { a.AuthorId, a.AuthorName }).ToList()
                .Select(a => new BookFilterOption { Value = a.AuthorId.ToString(), Text = a.AuthorName }).ToList());
        }

        internal static List<BookFilterOption> Publishers(DatabaseDataContext db)
        {
            return GetOrCreate("customer:publishers:v1", 60, () => db.Publishers.Where(p => !p.IsDeleted).OrderBy(p => p.PublisherName)
                .Select(p => new { p.PublisherId, p.PublisherName }).ToList()
                .Select(p => new BookFilterOption { Value = p.PublisherId.ToString(), Text = p.PublisherName }).ToList());
        }

        private sealed class BannerCandidate
        {
            public long BookId;
            public string CoverUrl;
            public int Stock;
        }

        internal static List<Book> Banner(DatabaseDataContext db, int? categoryId, bool onlyInStock)
        {
            var date = DateTime.UtcNow.AddHours(7).Date;
            var key = "customer:banner:v2:" + (categoryId.HasValue ? categoryId.Value.ToString() : "all") + ":" + onlyInStock + ":" + date.ToString("yyyyMMdd");
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var selected = GetOrCreate(key, 60, () =>
                {
                    var source = db.Books.Where(b => b.Active && !b.IsDeleted && b.CoverUrl != null && b.CoverUrl != "");
                    if (categoryId.HasValue) source = source.Where(b => b.CategoryId == categoryId.Value);
                    if (onlyInStock) source = source.Where(b => b.Stock > 0);
                    var watch = Stopwatch.StartNew();
                    // Rotation depends on the total number of valid covers. Keep text off this scan.
                    var rows = source.OrderBy(b => b.BookId)
                        .Select(b => new BannerCandidate { BookId = b.BookId, CoverUrl = b.CoverUrl, Stock = b.Stock })
                        .ToArray();
                    watch.Stop(); Metric("banner_sql_candidates", watch.Elapsed.TotalMilliseconds);
                    watch.Restart();
                    // Only check local files in parallel, never share a DataContext across workers.
                    var candidates = rows.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
                        .Where(b => Home_ctrl.HasUsableCover(b.CoverUrl)).ToList();
                    watch.Stop(); Metric("banner_covers", watch.Elapsed.TotalMilliseconds);
                    var day = (long)(date - new DateTime(2000, 1, 1)).TotalDays;
                    var available = Rotate(candidates.Where(b => b.Stock > 0).ToList(), day, 3);
                    if (available.Count < 3 && !onlyInStock)
                        available.AddRange(Rotate(candidates.Where(b => b.Stock <= 0).ToList(), day, 3 - available.Count));
                    return available;
                });
                if (selected.Count == 0) return new List<Book>();
                var ids = selected.Select(b => b.BookId).ToList();
                var freshWatch = Stopwatch.StartNew();
                var fresh = db.Books.Where(b => ids.Contains(b.BookId) && b.Active && !b.IsDeleted)
                    .Select(b => new { b.BookId, b.Title, b.Description, b.CoverUrl, b.Stock }).ToList();
                freshWatch.Stop(); Metric("banner_sql_fresh", freshWatch.Elapsed.TotalMilliseconds);
                if (fresh.Count == selected.Count && selected.All(s => fresh.Any(b => b.BookId == s.BookId && b.Stock == s.Stock && b.CoverUrl == s.CoverUrl && Home_ctrl.HasUsableCover(b.CoverUrl))))
                    return fresh.OrderBy(b => ids.IndexOf(b.BookId)).Select(b => new Book {
                        BookId = b.BookId, Title = b.Title, Description = b.Description,
                        CoverUrl = b.CoverUrl, Stock = b.Stock
                    }).ToList();
                HttpRuntime.Cache.Remove(key);
            }
            return new List<Book>();
        }

        private static void Metric(string name, double milliseconds)
        {
#if DEBUG
            if (HttpContext.Current != null) { HttpContext.Current.Items[name] = milliseconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture); if (name.StartsWith("banner_sql_", StringComparison.Ordinal)) HttpContext.Current.Items["home_db_queries"] = ((int?)(HttpContext.Current.Items["home_db_queries"]) ?? 0) + 1; }
#endif
        }
        private static List<BannerCandidate> Rotate(List<BannerCandidate> books, long day, int max)
        {
            if (books.Count == 0 || max <= 0) return new List<BannerCandidate>();
            var start = (int)(((day * 3) % books.Count + books.Count) % books.Count);
            return Enumerable.Range(0, Math.Min(max, books.Count)).Select(i => books[(start + i) % books.Count]).ToList();
        }
    }

}
