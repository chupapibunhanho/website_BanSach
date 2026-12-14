using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    public sealed class HomeService
    {
        private readonly Func<DatabaseDataContext> openCatalog;

        public HomeService() : this(CustomerCache.OpenCatalog) { }

        public HomeService(Func<DatabaseDataContext> openCatalog)
        {
            this.openCatalog = openCatalog ?? throw new ArgumentNullException(nameof(openCatalog));
        }

        public List<Book> Index()
        {
            using (var db = openCatalog())
                return CustomerCache.Banner(db, null, true);
        }

        public List<Book> BestSellersPartial()
        {
            using (var db = openCatalog())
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

        public List<Book> NewestPartial()
        {
            using (var db = openCatalog())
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

        public List<Category> CategoriesPartial()
        {
            using (var db = openCatalog())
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
    }
}
