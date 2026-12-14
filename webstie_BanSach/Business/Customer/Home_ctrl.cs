using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Web;
using System.Web.Hosting;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    internal static class Home_ctrl
    {
        public static List<Book> BestSellers()
        {
            using (var db = new DatabaseDataContext())
            {
                var ids = CustomerCache.TopBookIds(db);
                var books = db.Books.Where(b => ids.Contains(b.BookId) && !b.IsDeleted && b.Active).ToList();
                foreach (var book in books)
                {
                    book.SalesRank = ids.IndexOf(book.BookId) + 1;
                }
                ApplyRatings(db, books);
                ApplySoldCounts(db, books);
                return books.OrderBy(b => b.SalesRank).ToList();
            }
        }

        public static List<Book> Newest()
        {
            using (var db = new DatabaseDataContext())
            {
                var books = db.Books.Where(b => !b.IsDeleted && b.Active)
                    .OrderByDescending(b => b.CreatedAtUtc)
                    .ThenByDescending(b => b.BookId)
                    .Take(10).ToList();
                ApplyRatings(db, books);
                ApplySoldCounts(db, books);
                return books;
            }
        }

        public static List<Category> Categories()
        {
            using (var db = new DatabaseDataContext())
            {
                var categories = CustomerCache.Categories(db).Take(12).ToList();
                return categories;
            }
        }

        private static void ApplyRatings(DatabaseDataContext db, List<Book> books)
        {
            if (books.Count == 0) return;
            var ids = books.Select(b => b.BookId).ToList();
            var ratings = db.BookReviews.Where(r => !r.IsDeleted && r.Approved && r.Rating > 0 && ids.Contains(r.BookId))
                .GroupBy(r => r.BookId)
                .Select(g => new { BookId = g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
                .ToDictionary(r => r.BookId);
            foreach (var book in books)
            {
                if (ratings.TryGetValue(book.BookId, out var rating))
                {
                    book.AverageRating = rating.Average;
                    book.RatingCount = rating.Count;
                }
            }
        }

        private static void ApplySoldCounts(DatabaseDataContext db, List<Book> books)
        {
            if (books.Count == 0) return;
            var ids = books.Select(b => b.BookId).ToList();
            var totals = (from item in db.OrderItems
                          join order in db.Orders on item.OrderId equals order.OrderId
                          where order.StatusCode == "COMPLETED" && ids.Contains(item.BookId)
                          group item by item.BookId into items
                          select new { BookId = items.Key, Total = items.Sum(x => (long)x.Quantity) })
                         .ToDictionary(x => x.BookId, x => x.Total);
            foreach (var book in books)
                book.SoldCount = totals.TryGetValue(book.BookId, out var total) ? total : 0;
        }
        public static List<Book> Banner()
        {
            using (var db = new DatabaseDataContext())
                return CustomerCache.Banner(db, null, true);
        }

        internal static bool HasUsableCover(Book book)
        {
            var url = (book.CoverUrl ?? "").Trim().Replace('\\', '/');
            if (url.StartsWith("~/", StringComparison.Ordinal)) url = url.Substring(1);
            if (!url.StartsWith("/Content/", StringComparison.OrdinalIgnoreCase) || url.Contains("..") || url.IndexOfAny(new[] { '?', '#' }) >= 0)
                return false;
            try
            {
                var path = HostingEnvironment.MapPath("~" + url);
                if (path == null || !System.IO.File.Exists(path)) return false;
                var key = "customer:cover-valid:" + path;
                var cached = HttpRuntime.Cache[key] as bool?;
                if (cached.HasValue) return cached.Value;
                var dependency = new System.Web.Caching.CacheDependency(path);
                try
                {
                    bool valid;
                    using (var image = Image.FromFile(path)) valid = image.Width > 0 && image.Height > 0;
                    if (!dependency.HasChanged)
                    {
                        HttpRuntime.Cache.Insert(key, valid, dependency, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
                        dependency = null;
                    }
                    return valid;
                }
                finally { if (dependency != null) dependency.Dispose(); }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.ExternalException || ex is OutOfMemoryException || ex is HttpException)
            {
                return false;
            }
        }

    }
}
