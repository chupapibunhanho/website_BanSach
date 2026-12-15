using System;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    public sealed class CartLine
    {
        public long Id { get; set; }
        public long BookId { get; set; }
        public string Title { get; set; }
        public string CoverUrl { get; set; }
        public string Authors { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public int Quantity { get; set; }
        public bool Available { get; set; }
    }

    public sealed class CartService
    {
        public const int MaxQuantity = 1000;

        public IList<CartLine> Get(long userId)
        {
            using (var db = new DatabaseDataContext())
            {
                var lines = (from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId
                             join b in db.Books on i.BookId equals b.BookId
                             where c.UserId == userId
                             orderby i.CartItemId descending
                             select new CartLine { Id = i.CartItemId, BookId = b.BookId, Title = b.Title,
                                 CoverUrl = b.CoverUrl, Price = b.Price, Stock = b.Stock, Quantity = i.Quantity,
                                 Available = b.Active && !b.IsDeleted }).ToList();
                if (lines.Count == 0) return lines;
                var authors = (from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId
                               join ba in db.BookAuthors on i.BookId equals ba.BookId
                               join a in db.Authors on ba.AuthorId equals a.AuthorId
                               where c.UserId == userId && !a.IsDeleted
                               select new { ba.BookId, a.AuthorName }).ToList().GroupBy(x => x.BookId)
                               .ToDictionary(x => x.Key, x => string.Join(", ", x.Select(a => a.AuthorName)));
                foreach (var line in lines) { string names; line.Authors = authors.TryGetValue(line.BookId, out names) ? names : ""; }
                return lines;
            }
        }

        public long Count(long userId)
        {
            using (var db = new DatabaseDataContext())
                return (from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId
                        where c.UserId == userId select (long?)i.Quantity).Sum() ?? 0;
        }

        private static void LockUser(DatabaseDataContext db, long userId)
        {
            if (!db.ExecuteQuery<long>("SELECT UserId FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserId={0}", userId).Any())
                throw new InvalidOperationException("Tài khoản không hợp lệ.");
        }

        private static TransactionScope Transaction()
        {
            return new TransactionScope(TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.Serializable, Timeout = TimeSpan.FromSeconds(20) });
        }

        internal static int CombinedQuantity(int current, int quantity, int stock)
        {
            var total = (long)current + quantity;
            if (total > stock || total > MaxQuantity) throw new InvalidOperationException("Số lượng vượt tồn kho hoặc giới hạn cho phép.");
            return (int)total;
        }

        public void Add(long userId, long bookId, int quantity)
        {
            if (bookId <= 0 || quantity <= 0 || quantity > MaxQuantity) throw new InvalidOperationException("Số lượng hoặc sách không hợp lệ.");
            using (var tx = Transaction()) using (var db = new DatabaseDataContext())
            {
                LockUser(db, userId);
                var book = db.Books.SingleOrDefault(b => b.BookId == bookId && b.Active && !b.IsDeleted);
                if (book == null) throw new InvalidOperationException("Sách không tồn tại hoặc không còn kinh doanh.");
                var cart = db.ShoppingCarts.SingleOrDefault(c => c.UserId == userId);
                if (cart == null) { cart = new ShoppingCart { UserId = userId, CreatedAtUtc = DateTime.UtcNow }; db.ShoppingCarts.InsertOnSubmit(cart); db.SubmitChanges(); }
                var item = db.CartItems.SingleOrDefault(i => i.CartId == cart.CartId && i.BookId == bookId);
                var total = CombinedQuantity(item?.Quantity ?? 0, quantity, book.Stock);
                if (item == null) db.CartItems.InsertOnSubmit(new CartItem { CartId = cart.CartId, BookId = bookId, Quantity = quantity });
                else item.Quantity = total;
                db.SubmitChanges(); tx.Complete();
            }
        }

        public void Update(long userId, long itemId, int quantity)
        {
            if (itemId <= 0 || quantity <= 0 || quantity > MaxQuantity) throw new InvalidOperationException("Số lượng không hợp lệ.");
            using (var tx = Transaction()) using (var db = new DatabaseDataContext())
            {
                LockUser(db, userId);
                var item = (from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId
                            where c.UserId == userId && i.CartItemId == itemId select i).SingleOrDefault();
                if (item == null) throw new OwnedResourceNotFoundException();
                var book = db.Books.SingleOrDefault(b => b.BookId == item.BookId && b.Active && !b.IsDeleted);
                if (book == null || quantity > book.Stock) throw new InvalidOperationException("Sách không còn bán hoặc số lượng vượt tồn kho hiện tại.");
                item.Quantity = quantity; db.SubmitChanges(); tx.Complete();
            }
        }

        public void Remove(long userId, long[] ids)
        {
            if (ids == null || ids.Length == 0 || ids.Length > 1000 || ids.Any(i => i <= 0)) throw new InvalidOperationException("Danh sách sản phẩm không hợp lệ.");
            ids = ids.Distinct().ToArray();
            using (var tx = Transaction()) using (var db = new DatabaseDataContext())
            {
                LockUser(db, userId);
                var items = (from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId
                             where c.UserId == userId && ids.Contains(i.CartItemId) select i).ToList();
                if (items.Count != ids.Length) throw new OwnedResourceNotFoundException();
                db.CartItems.DeleteAllOnSubmit(items); db.SubmitChanges(); tx.Complete();
            }
        }
    }
}
