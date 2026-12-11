using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Services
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
                var existing = db.Orders.SingleOrDefault(x => x.OrderCode == orderCode);
                if (existing != null) {
                    if (existing.UserId != userId) throw new InvalidOperationException("Phiên đặt hàng không hợp lệ.");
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
                var bookIds = quote.Lines.Select(x => x.BookId).Distinct().OrderBy(x => x).ToArray();
                var books = db.Books.Where(b => bookIds.Contains(b.BookId)).ToList();
                if (books.Count != bookIds.Length) throw new InvalidOperationException("Một số sách không còn tồn tại.");
                foreach (var line in quote.Lines.OrderBy(x => x.BookId))
                {
                    var lockedBook = db.ExecuteQuery<long>("SELECT BookId FROM dbo.Books WITH (UPDLOCK,HOLDLOCK) WHERE BookId={0}", line.BookId).ToList();
                    var b = books.Single(x => x.BookId == line.BookId);
                    db.Refresh(System.Data.Linq.RefreshMode.OverwriteCurrentValues, b);
                    if (lockedBook.Count != 1 || !b.Active || b.IsDeleted || b.Stock < line.Quantity)
                        throw new InvalidOperationException("Sách không còn bán hoặc không đủ tồn kho: " + line.Title);
                    if (b.Price != line.UnitPrice) throw new InvalidOperationException("Giá sách đã thay đổi. Vui lòng kiểm tra lại trước khi đặt hàng.");
                }
                VoucherQuote voucher=null;
                if(!string.IsNullOrEmpty(voucherCode)) {
                    if(!userId.HasValue) throw new VoucherException("Vui lòng đăng nhập để sử dụng mã giảm giá.");
                    voucher=new VoucherService().Validate(db,userId.Value,voucherCode,quote.Subtotal,true);
                    if(!expectedDiscount.HasValue || expectedDiscount.Value!=voucher.Discount) throw new VoucherException("Mức giảm giá đã thay đổi. Vui lòng áp dụng lại mã và xác nhận.");
                }
                var method = db.PaymentMethods.SingleOrDefault(x => x.MethodCode == "COD");
                if (method == null) throw new InvalidOperationException("Phương thức COD chưa khả dụng.");
                var order = new Order { OrderCode = orderCode, UserId = userId, BuyerName = name, BuyerEmail = email,
                    BuyerPhone = phone, ShipAddress = address, StatusCode = "PENDING", PaymentStatusCode = "UNPAID",
                    PaymentMethodId = method.MethodId, Subtotal = quote.Subtotal, DiscountTotal = voucher == null ? 0 : voucher.Discount, ShippingFee = ShippingFee, CreatedAtUtc = DateTime.UtcNow };
                db.Orders.InsertOnSubmit(order); db.SubmitChanges();
                foreach (var line in quote.Lines)
                    db.OrderItems.InsertOnSubmit(new OrderItem { OrderId = order.OrderId, BookId = line.BookId, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
                db.SubmitChanges(); // TR_OrderItems_CheckStock checks and deducts stock.
                if(voucher!=null) {
                    db.CouponRedemptions.InsertOnSubmit(new CouponRedemption {CouponId=voucher.CouponId,OrderId=order.OrderId,UserId=userId.Value,AmountApplied=voucher.Discount,RedeemedAtUtc=DateTime.UtcNow});
                    db.SubmitChanges(); // Trigger increments UsedCount in this transaction.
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
