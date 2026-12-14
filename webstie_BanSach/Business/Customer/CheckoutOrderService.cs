using webstie_BanSach.Business.Shared;
using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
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
                OrderLedger.RequireApplicationLedger(db);
                var existing = db.ExecuteQuery<Order>("SELECT * FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE OrderCode={0}", orderCode).SingleOrDefault();
                if (existing != null) {
                    if (existing.UserId != userId) throw new InvalidOperationException("Phiên đặt hàng không hợp lệ.");
                    if (existing.StatusCode == "CANCELLED" || !OrderLedger.HasExactDebit(db, existing.OrderId))
                        throw new InvalidOperationException("Đơn đã hủy hoặc chưa đối soát được tồn kho. Vui lòng kiểm tra đơn hàng.");
                    tx.Complete(); return existing.OrderId;
                }
                if (userId.HasValue)
                {
                    var locked = db.ExecuteQuery<long>("SELECT UserId FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserId={0} AND IsActive=1", userId.Value).ToList();
                    if (locked.Count != 1) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                    var accountEmail = db.Users.Where(x => x.UserId == userId.Value).Select(x => x.Email).Single();
                    if (!string.Equals((accountEmail ?? "").Trim(), (email ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Vui lòng sử dụng email của tài khoản đang đăng nhập.");
                    if (selectedAddressId.HasValue) AddressService.VerifyCheckout(db,userId.Value,selectedAddressId.Value,selectedAddressVersion,name,phone,selectedLine,selectedCity);
                }
                else if (db.ExecuteQuery<long>("SELECT TOP (1) u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) WHERE u.Email={0}", email).Any())
                    throw new InvalidOperationException("Email này đã được đăng ký, vui lòng đăng nhập.");
                if (quote == null || quote.Lines == null || !quote.Lines.Any() || quote.Lines.Any(l => l.Quantity <= 0))
                    throw new InvalidOperationException("Giỏ hàng không hợp lệ.");
                var idsToLock = quote.Lines.Select(l => l.BookId).Distinct().OrderBy(id => id).ToArray();
                var parameters = string.Join(",", idsToLock.Select((id,i) => "{" + i + "}"));
                var books = db.ExecuteQuery<Book>(@"SELECT * FROM dbo.Books WITH (UPDLOCK,HOLDLOCK)
                    WHERE BookId IN (" + parameters + ") ORDER BY BookId",idsToLock.Cast<object>().ToArray())
                    .ToDictionary(b => b.BookId);
                foreach (var line in quote.Lines)
                {
                    Book book;
                    if (!books.TryGetValue(line.BookId,out book) || !book.Active || book.IsDeleted || book.Stock < line.Quantity)
                        throw new InvalidOperationException("Sách không còn bán hoặc không đủ tồn kho: " + line.Title);
                    if (book.Price != line.UnitPrice) throw new InvalidOperationException("Giá sách đã thay đổi. Vui lòng kiểm tra lại.");
                }
                VoucherQuote voucher=null;
                if(!string.IsNullOrEmpty(voucherCode)) {
                    if(!userId.HasValue) throw new VoucherException("Vui lòng đăng nhập để sử dụng mã giảm giá.");
                    voucher=new VoucherService().Validate(db,userId.Value,voucherCode,quote.Subtotal,true);
                    if(!expectedDiscount.HasValue || expectedDiscount.Value!=voucher.Discount) throw new VoucherException("Mức giảm giá đã thay đổi. Vui lòng áp dụng lại mã và xác nhận.");
                }
                var method = db.ExecuteQuery<PaymentMethod>("SELECT * FROM dbo.PaymentMethods WHERE MethodCode='COD' AND IsActive=1").SingleOrDefault();
                if (method == null) throw new InvalidOperationException("Phương thức COD chưa khả dụng.");
                var order = new Order { OrderCode = orderCode, UserId = userId, BuyerName = name, BuyerEmail = email,
                    BuyerPhone = phone, ShipAddress = address, StatusCode = "PENDING", PaymentStatusCode = "UNPAID",
                    PaymentMethodId = method.MethodId, Subtotal = quote.Subtotal, DiscountTotal = voucher == null ? 0 : voucher.Discount, ShippingFee = ShippingFee, CreatedAtUtc = DateTime.UtcNow };
                db.Orders.InsertOnSubmit(order); db.SubmitChanges();
                foreach (var line in quote.Lines)
                    db.OrderItems.InsertOnSubmit(new OrderItem { OrderId = order.OrderId, BookId = line.BookId, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
                db.SubmitChanges();
                OrderLedger.Debit(db,order.OrderId);
                if(voucher!=null) {
                    db.CouponRedemptions.InsertOnSubmit(new CouponRedemption {CouponId=voucher.CouponId,OrderId=order.OrderId,UserId=userId.Value,AmountApplied=voucher.Discount,RedeemedAtUtc=DateTime.UtcNow});
                    db.SubmitChanges();
                    if (db.ExecuteCommand(@"UPDATE dbo.Coupons SET UsedCount=UsedCount+1 WHERE CouponId={0}
                        AND IsActive=1 AND (MaxUses IS NULL OR UsedCount<MaxUses)", voucher.CouponId) != 1)
                        throw new VoucherException("Mã đã hết lượt hoặc bị khóa.");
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
