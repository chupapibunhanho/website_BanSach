using System;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    // T1 is reserved for this checkout. Its order and verified stock deltas commit together.
    // The checksum detects edited quantities; it does not authenticate a caller.
    internal static class CheckoutInventory
    {
        internal static string Code(string nonce, long userId, IEnumerable<(long BookId, int Quantity)> lines)
        {
            var totals = lines.GroupBy(i => i.BookId).OrderBy(g => g.Key)
                .Select(g => FormattableString.Invariant($"{g.Key}:{g.Sum(i => (long)i.Quantity)}"));
            var input = FormattableString.Invariant($"{nonce}:{userId}:") + string.Join(",", totals);
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return "T1" + nonce + BitConverter.ToString(hash, 0, 6).Replace("-", "");
            }
        }

        internal static bool Matches(string code, long userId, IEnumerable<(long BookId, int Quantity)> lines)
        {
            return code != null && code.Length == 32 && code.StartsWith("T1", StringComparison.Ordinal)
                && lines.Any() && code == Code(code.Substring(2, 18), userId, lines);
        }
    }

    public sealed class CheckoutOrderService
    {
        public const decimal ShippingFee = 25000m;

        // The random code is fixed when the checkout starts and has a unique constraint in SQL Server.
        public long Place(string orderCode, long? userId, CheckoutQuote quote, string name, string email, string phone, string address, long? selectedAddressId = null, string selectedAddressVersion = null, string selectedLine = null, string selectedCity = null, string voucherCode = null, decimal? expectedDiscount = null)
        {
            using (var tx = new TransactionScope(TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.Serializable, Timeout = TimeSpan.FromSeconds(30) }))
            using (var db = new DatabaseDataContext())
            {
                db.Connection.Open();
                if (string.IsNullOrWhiteSpace(orderCode) || quote?.Lines == null || !quote.Lines.Any() ||
                    quote.Lines.Any(l => l.Quantity <= 0 || (!userId.HasValue && l.CartItemId.HasValue)))
                    throw new InvalidOperationException("Giỏ hàng không hợp lệ.");
                var existing = db.ExecuteQuery<Order>("SELECT * FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE OrderCode={0}", orderCode).SingleOrDefault();
                if (existing != null) {
                    if (existing.UserId != userId || (!userId.HasValue &&
                        !string.Equals(existing.BuyerEmail, email, StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidOperationException("Phiên đặt hàng không hợp lệ.");
                    // The committed lines replace the application ledger for idempotent retries.
                    var saved = db.OrderItems.Where(i => i.OrderId == existing.OrderId)
                        .OrderBy(i => i.BookId).ThenBy(i => i.Quantity).ThenBy(i => i.UnitPrice)
                        .Select(i => new { i.BookId, i.Quantity, i.UnitPrice }).ToList();
                    var requested = quote.Lines.OrderBy(i => i.BookId).ThenBy(i => i.Quantity).ThenBy(i => i.UnitPrice)
                        .Select(i => new { i.BookId, i.Quantity, i.UnitPrice });
                    if (existing.StatusCode == "CANCELLED" || !saved.SequenceEqual(requested))
                        throw new InvalidOperationException("Đơn đã hủy hoặc không khớp phiên đặt hàng.");
                    tx.Complete(); return existing.OrderId;
                }
                if (userId.HasValue)
                {
                    var accountEmail = db.ExecuteQuery<string>("SELECT Email FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserId={0} AND IsActive=1", userId.Value).SingleOrDefault();
                    if (accountEmail == null) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                    if (!string.Equals((accountEmail ?? "").Trim(), (email ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Vui lòng sử dụng email của tài khoản đang đăng nhập.");
                    if (selectedAddressId.HasValue) AddressService.VerifyCheckout(db,userId.Value,selectedAddressId.Value,selectedAddressVersion,name,phone,selectedLine,selectedCity);
                }
                else if (db.ExecuteQuery<long>("SELECT TOP (1) u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) WHERE u.Email={0}", email).Any())
                    throw new InvalidOperationException("Email này đã được đăng ký, vui lòng đăng nhập.");
                var quantities = quote.Lines.GroupBy(l => l.BookId).ToDictionary(g => g.Key, g => g.Sum(l => (long)l.Quantity));
                var idsToLock = quantities.Keys.OrderBy(id => id).ToArray();
                var parameters = string.Join(",", idsToLock.Select((id,i) => "{" + i + "}"));
                var books = db.ExecuteQuery<Book>(@"SELECT * FROM dbo.Books WITH (UPDLOCK,HOLDLOCK)
                    WHERE BookId IN (" + parameters + ") ORDER BY BookId",idsToLock.Cast<object>().ToArray())
                    .ToDictionary(b => b.BookId);
                foreach (var line in quote.Lines)
                {
                    Book book;
                    if (!books.TryGetValue(line.BookId,out book) || !book.Active || book.IsDeleted || book.Stock < quantities[line.BookId])
                        throw new InvalidOperationException("Sách không còn bán hoặc không đủ tồn kho: " + line.Title);
                    if (book.Price != line.UnitPrice) throw new InvalidOperationException("Giá sách đã thay đổi. Vui lòng kiểm tra lại.");
                }
                VoucherQuote voucher=null;
                if(!string.IsNullOrEmpty(voucherCode)) {
                    if(!userId.HasValue) throw new VoucherException("Vui lòng đăng nhập để sử dụng mã giảm giá.");
                    voucher=new VoucherService().Validate(db,userId.Value,voucherCode,quote.Subtotal,true);
                    if(!expectedDiscount.HasValue || expectedDiscount.Value!=voucher.Discount) throw new VoucherException("Mức giảm giá đã thay đổi. Vui lòng áp dụng lại mã và xác nhận.");
                }
                var methodId = db.PaymentMethods.Where(m => m.MethodCode == "COD" && m.IsActive)
                    .Select(m => (int?)m.MethodId).SingleOrDefault();
                if (!methodId.HasValue) throw new InvalidOperationException("Phương thức COD chưa khả dụng.");
                var order = new Order { OrderCode = orderCode, UserId = userId, BuyerName = name, BuyerEmail = email,
                    BuyerPhone = phone, ShipAddress = address, StatusCode = "PENDING", PaymentStatusCode = "UNPAID",
                    PaymentMethodId = methodId.Value, Subtotal = quote.Subtotal, DiscountTotal = voucher == null ? 0 : voucher.Discount, ShippingFee = ShippingFee, CreatedAtUtc = DateTime.UtcNow };
                db.Orders.InsertOnSubmit(order); db.SubmitChanges();
                foreach (var line in quote.Lines)
                    db.OrderItems.InsertOnSubmit(new OrderItem { OrderId = order.OrderId, BookId = line.BookId, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
                db.SubmitChanges();
                // Triggers own both counters. Verify deltas under lock using fresh scalar projections.
                var stocks = db.Books.Where(b => idsToLock.Contains(b.BookId))
                    .Select(b => new { b.BookId, b.Stock }).ToList();
                if (stocks.Count != quantities.Count || stocks.Any(b => b.Stock != books[b.BookId].Stock - quantities[b.BookId]))
                    throw new InvalidOperationException("Không thể xác nhận tồn kho sau khi đặt hàng.");
                if(voucher!=null) {
                    db.CouponRedemptions.InsertOnSubmit(new CouponRedemption {CouponId=voucher.CouponId,OrderId=order.OrderId,UserId=userId.Value,AmountApplied=voucher.Discount,RedeemedAtUtc=DateTime.UtcNow});
                    db.SubmitChanges();
                    var used = db.Coupons.Where(c => c.CouponId == voucher.CouponId).Select(c => c.UsedCount).Single();
                    if (used != voucher.UsedCountBefore + 1)
                        throw new VoucherException("Không thể xác nhận lượt dùng mã giảm giá.");
                }
                if (userId.HasValue && quote.Lines.Any(x => x.CartItemId.HasValue))
                {
                    var ids = quote.Lines.Where(x => x.CartItemId.HasValue).Select(x => x.CartItemId.Value).ToArray();
                    var items = (from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId
                                 where c.UserId == userId.Value && ids.Contains(i.CartItemId) select i).ToList();
                    if (items.Count != ids.Length) throw new InvalidOperationException("Giỏ hàng đã thay đổi, vui lòng kiểm tra lại.");
                    foreach (var item in items)
                    {
                        var selected = quote.Lines.Single(x => x.CartItemId == item.CartItemId);
                        if (item.BookId != selected.BookId || item.Quantity < selected.Quantity) throw new InvalidOperationException("Giỏ hàng đã thay đổi, vui lòng kiểm tra lại.");
                        if (item.Quantity == selected.Quantity) db.CartItems.DeleteOnSubmit(item);
                        else item.Quantity -= selected.Quantity;
                    }
                    db.SubmitChanges();
                }
                tx.Complete(); return order.OrderId;
            }
        }
    }
}
