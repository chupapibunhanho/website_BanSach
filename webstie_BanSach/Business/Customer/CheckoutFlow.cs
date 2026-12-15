using System;
using System.Linq;
using webstie_BanSach.Models;
using webstie_BanSach.Security;

namespace webstie_BanSach.Business.Customer
{
    public sealed class CheckoutFlow
    {
        public string Token, Email, Name, Phone, City, Ward, Address;
        private readonly string nonce = Guid.NewGuid().ToString("N");
        public string OrderCode => UserId.HasValue && Quote != null
            ? CheckoutInventory.Code(nonce.Substring(0, 18), UserId.Value, Quote.Lines.Select(i => (i.BookId, i.Quantity)))
            : nonce;
        public long? UserId;
        public DateTime ExpiresUtc;
        public DateTime OrderCreatedAtUtc;
        public CheckoutQuote Quote;
        public CheckoutEmailVerification Verification;
        public long? OrderId;
        public long EmailRevision;
        public string SelectedEmail;
        public System.Collections.Generic.IList<webstie_BanSach.ViewModels.AddressItem> Addresses;
        public long? SelectedAddressId;
        public string SelectedAddressVersion;
        public string VoucherCode, OrderVoucherCode;
        public decimal VoucherDiscount, OrderSubtotal, OrderDiscount, OrderShipping;
    }

    internal static class Checkout_ctrl
    {
        public static void PopulateCustomer(CheckoutFlow f) {
            using (var db = new DatabaseDataContext()) {
                var u = db.Users.Where(x => x.UserId == f.UserId.Value && x.IsActive).Select(x => new { x.FullName, x.Email }).SingleOrDefault();
                if (u == null) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                f.Name = u.FullName; f.Email = u.Email;
            }
            f.Addresses = new AddressService().List(f.UserId.Value);
            var a = f.Addresses.FirstOrDefault(x => x.IsDefault && AddressService.Usable(x));
            if (a != null) SelectAddress(f,a);
        }
        public static void SelectAddress(CheckoutFlow f, webstie_BanSach.ViewModels.AddressItem a) { f.SelectedAddressId=a.Id; f.SelectedAddressVersion=a.Version; f.Name=a.Name; f.Phone=a.Phone; f.Address=a.Line; f.City=a.City; f.Ward=""; }
        public static bool RegisteredAccount(string email) {
            using (var db = new DatabaseDataContext())
                return db.Users.Any(u => u.Email == email);
        }

        public static string AccountEmail(long userId)
        {
            using (var db = new DatabaseDataContext())
                return db.Users.Where(x => x.UserId == userId && x.IsActive).Select(x => x.Email).SingleOrDefault();
        }

        public static void LoadReceipt(CheckoutFlow f)
        {
            using (var db = new DatabaseDataContext())
            {
                var saved = db.Orders.Where(x => x.OrderId == f.OrderId.Value)
                    .Select(x => new { x.CreatedAtUtc, x.Subtotal, x.DiscountTotal, x.ShippingFee }).Single();
                f.OrderCreatedAtUtc = saved.CreatedAtUtc;
                f.OrderSubtotal = saved.Subtotal;
                f.OrderDiscount = saved.DiscountTotal;
                f.OrderShipping = saved.ShippingFee;
                var code = (from r in db.CouponRedemptions join coupon in db.Coupons on r.CouponId equals coupon.CouponId
                            where r.OrderId == f.OrderId.Value select coupon.Code).SingleOrDefault();
                f.OrderVoucherCode = code == null ? null : (f.VoucherCode ?? code);
            }
        }

        public static void VerifyCurrentQuote(CheckoutFlow f, CheckoutQuoteService quotes) {
            var fresh=f.Quote.Lines.Any(x=>x.CartItemId.HasValue)
                ? quotes.Cart(f.UserId.Value,f.Quote.Lines.Select(x=>x.CartItemId.Value).ToArray())
                : quotes.BuyNow(f.Quote.Lines[0].BookId,f.Quote.Lines[0].Quantity);
            if(fresh.Lines.Count!=f.Quote.Lines.Count || fresh.Lines.Any(x=>!f.Quote.Lines.Any(y=>y.BookId==x.BookId && y.CartItemId==x.CartItemId && y.Quantity==x.Quantity && y.UnitPrice==x.UnitPrice)))
                throw new VoucherException("Sản phẩm hoặc giá đã thay đổi. Vui lòng mở lại thanh toán.");
        }
    }
}
