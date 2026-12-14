using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    /// <summary>Reads the current catalog and ownership data; it never creates an order or changes a cart.</summary>
    public sealed class CheckoutQuoteLine
    {
        public long BookId { get; set; }
        public long? CartItemId { get; set; }
        public string Title { get; set; }
        public string CoverUrl { get; set; }
        public int Quantity { get; set; }
        public int Stock { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get { return UnitPrice * Quantity; } }
    }

    public sealed class CheckoutQuote
    {
        public IList<CheckoutQuoteLine> Lines { get; set; }
        public decimal Subtotal { get { return Lines.Sum(x => x.LineTotal); } }
    }

    public sealed class CheckoutQuoteService
    {
        // Orders.Subtotal is decimal(12,2); reject values that cannot be persisted.
        private const decimal MaxSubtotal = 9999999999.99m;

        public CheckoutQuote BuyNow(long bookId, int quantity)
        {
            if (bookId <= 0 || quantity <= 0 || quantity > CartService.MaxQuantity)
                throw new InvalidOperationException("Sách hoặc số lượng không hợp lệ.");
            using (var db = new DatabaseDataContext())
            {
                var row = db.Books.Where(b => b.BookId == bookId && b.Active && !b.IsDeleted)
                    .Select(b => new { b.BookId, b.Title, b.CoverUrl, b.Price, b.Stock }).SingleOrDefault();
                if (row == null || row.Stock < quantity)
                    throw new InvalidOperationException("Sách không còn bán hoặc không đủ tồn kho.");
                return Validate(new[] { new CheckoutQuoteLine { BookId = row.BookId, Title = row.Title,
                    CoverUrl = row.CoverUrl, Quantity = quantity, Stock = row.Stock, UnitPrice = row.Price } });
            }
        }

        public CheckoutQuote Cart(long userId, long[] itemIds)
        {
            if (userId <= 0 || itemIds == null || itemIds.Length == 0 || itemIds.Length > 1000 || itemIds.Any(x => x <= 0))
                throw new InvalidOperationException("Danh sách sản phẩm không hợp lệ.");
            var ids = itemIds.Distinct().ToArray();
            if (ids.Length != itemIds.Length) throw new InvalidOperationException("Danh sách sản phẩm bị trùng.");
            using (var db = new DatabaseDataContext())
            {
                var rows = (from c in db.ShoppingCarts
                            join i in db.CartItems on c.CartId equals i.CartId
                            join b in db.Books on i.BookId equals b.BookId
                            where c.UserId == userId && ids.Contains(i.CartItemId)
                            select new { i.CartItemId, i.BookId, i.Quantity, b.Title, b.CoverUrl,
                                b.Stock, b.Price, b.Active, b.IsDeleted }).ToList();
                if (rows.Count != ids.Length) throw new InvalidOperationException("Sản phẩm không tồn tại hoặc không thuộc giỏ hàng của bạn.");
                if (rows.Any(x => !x.Active || x.IsDeleted)) throw new InvalidOperationException("Một số sách không còn kinh doanh.");
                if (rows.Any(x => x.Stock <= 0)) throw new InvalidOperationException("Một số sách đã hết hàng.");
                if (rows.Any(x => x.Quantity <= 0 || x.Quantity > CartService.MaxQuantity)) throw new InvalidOperationException("Số lượng sách không hợp lệ.");
                if (rows.Any(x => x.Stock < x.Quantity)) throw new InvalidOperationException("Số lượng sách vượt tồn kho hiện tại.");
                return Validate(rows.Select(x => new CheckoutQuoteLine { BookId = x.BookId, CartItemId = x.CartItemId,
                    Quantity = x.Quantity, Title = x.Title, CoverUrl = x.CoverUrl, Stock = x.Stock, UnitPrice = x.Price }).ToList());
            }
        }

        private static CheckoutQuote Validate(IList<CheckoutQuoteLine> lines)
        {
            var quote = new CheckoutQuote { Lines = lines };
            if (lines.Count == 0 || lines.Any(x => x.UnitPrice < 0) || quote.Subtotal > MaxSubtotal)
                throw new InvalidOperationException("Tổng tiền đơn hàng không hợp lệ.");
            return quote;
        }
    }
}
