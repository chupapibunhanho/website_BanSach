using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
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
                if (ids.Count == 0) return new List<Book>();
                var books = Cards(db.Books.Where(b => ids.Contains(b.BookId) && !b.IsDeleted && b.Active));
                foreach (var book in books)
                    book.SalesRank = ids.IndexOf(book.BookId) + 1;
                return books.OrderBy(b => b.SalesRank).ToList();
            }
        }

        public static List<Book> Newest()
        {
            using (var db = new DatabaseDataContext())
            {
                return Cards(db.Books.Where(b => !b.IsDeleted && b.Active)
                    .OrderByDescending(b => b.CreatedAtUtc)
                    .ThenByDescending(b => b.BookId)
                    .Take(10));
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

        private static List<Book> Cards(IQueryable<Book> selection)
        {
            // Keep aggregates in SQL and independent so sales and reviews cannot multiply each other.
            var rows = from b in selection
                       let reviews = b.BookReviews.Where(r => !r.IsDeleted && r.Approved && r.Rating > 0)
                       select new {
                           b.BookId, b.Title, b.CoverUrl, b.Description, b.Price, b.Stock, b.CreatedAtUtc,
                           Average = reviews.Average(r => (double?)r.Rating) ?? 0,
                           ReviewCount = reviews.Count(),
                           Sold = b.OrderItems.Where(i => i.Order.StatusCode == "COMPLETED")
                               .Sum(i => (long?)i.Quantity) ?? 0
                       };
            return rows.AsEnumerable().Select(b => new Book {
                BookId = b.BookId, Title = b.Title, CoverUrl = b.CoverUrl, Description = b.Description,
                Price = b.Price, Stock = b.Stock, CreatedAtUtc = b.CreatedAtUtc,
                AverageRating = b.Average, RatingCount = b.ReviewCount, SoldCount = b.Sold
            }).ToList();
        }

        public static List<Book> Banner()
        {
            using (var db = new DatabaseDataContext())
                return CustomerCache.Banner(db, null, true);
        }

        internal static bool HasUsableCover(string coverUrl)
        {
            var url = (coverUrl ?? "").Trim().Replace('\\', '/');
            if (url.StartsWith("~/", StringComparison.Ordinal)) url = url.Substring(1);
            if (!url.StartsWith("/Content/", StringComparison.OrdinalIgnoreCase) || url.Contains("..") || url.IndexOfAny(new[] { '?', '#' }) >= 0)
                return false;
            try
            {
                var path = HostingEnvironment.MapPath("~" + url);
                if (path == null) return false;
                var key = "customer:cover-valid:" + path;
                var cached = HttpRuntime.Cache[key] as bool?;
                if (cached.HasValue) return cached.Value;
                if (!System.IO.File.Exists(path)) return false;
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
