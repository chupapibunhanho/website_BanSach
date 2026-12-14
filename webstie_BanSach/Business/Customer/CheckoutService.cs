using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using webstie_BanSach.Models;
using webstie_BanSach.ViewModels;
using webstie_BanSach.Infrastructure;
using webstie_BanSach.Security;

namespace webstie_BanSach.Business.Customer
{
    public sealed class CheckoutEmailResult
    {
        public CheckoutOtpStatus Status { get; set; }
        public bool Registered { get; set; }
        public bool Limited { get; set; }
        public string Error { get; set; }
    }

    public sealed class CheckoutService
    {
        private readonly Func<DatabaseDataContext> open;
        private readonly CheckoutQuoteService quotes = new CheckoutQuoteService();
        private readonly VoucherService vouchers = new VoucherService();

        public CheckoutService() : this(() => new DatabaseDataContext()) { }
        public CheckoutService(Func<DatabaseDataContext> open)
        {
            this.open = open ?? throw new ArgumentNullException(nameof(open));
        }

        public CheckoutFlow BuyNow(long? customerId, long bookId, int quantity)
        {
            return Create(customerId, quotes.BuyNow(bookId, quantity));
        }

        public CheckoutFlow FromCart(long customerId, long[] ids, VoucherSelection selected,
            string confirmedVoucher, out string notice)
        {
            var f = Create(customerId, quotes.Cart(customerId, ids));
            notice = null;
            if (selected != null && selected.UserId == customerId && !string.IsNullOrEmpty(confirmedVoucher)
                && string.Equals(selected.Code, confirmedVoucher, StringComparison.OrdinalIgnoreCase))
            {
                try { ApplyVoucher(f, selected.Code); }
                catch (VoucherException ex) { notice = ex.Message + " Vui lòng chọn lại mã."; }
            }
            return f;
        }

        public bool Resume(CheckoutFlow f, long customerId, out bool priceChanged)
        {
            priceChanged = false;
            if (f == null || f.UserId.HasValue || f.Quote == null || f.Quote.Lines.Count != 1 ||
                f.Quote.Lines[0].CartItemId.HasValue) return false;

            var original = f.Quote.Lines[0];
            f.Quote = quotes.BuyNow(original.BookId, original.Quantity);
            priceChanged = f.Quote.Lines[0].UnitPrice != original.UnitPrice;
            f.UserId = customerId;
            f.Token = RegistrationOtp.Token();
            f.Verification = new CheckoutEmailVerification(f.Token);
            PopulateCustomer(f);
            return true;
        }

        private CheckoutFlow Create(long? customerId, CheckoutQuote quote)
        {
            var token = RegistrationOtp.Token();
            var f = new CheckoutFlow {
                Token = token, OrderCode = Guid.NewGuid().ToString("N"), UserId = customerId,
                ExpiresUtc = DateTime.UtcNow.AddMinutes(30), Quote = quote,
                Verification = new CheckoutEmailVerification(token)
            };
            if (customerId.HasValue) PopulateCustomer(f);
            return f;
        }

        private void PopulateCustomer(CheckoutFlow f) {
            using (var db = open()) {
                var u = db.Users.Where(x => x.UserId == f.UserId.Value && x.IsActive).Select(x => new { x.FullName, x.Email }).SingleOrDefault();
                if (u == null) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                f.Name = u.FullName; f.Email = u.Email;
            }
            f.Addresses = new AddressService().List(f.UserId.Value);
            var a = f.Addresses.FirstOrDefault(x => x.IsDefault && AddressService.Usable(x));
            if (a != null) SelectAddress(f,a);
        }
        private static void SelectAddress(CheckoutFlow f, AddressItem a) { f.SelectedAddressId=a.Id; f.SelectedAddressVersion=a.Version; f.Name=a.Name; f.Phone=a.Phone; f.Address=a.Line; f.City=a.City; f.Ward=""; }
        public bool RegisteredAccount(string email) {
            using (var db = open())
                return db.Users.Any(u => u.Email == email);
        }
        public static string NormalizeEmail(string email) {
            email = (email ?? "").Trim().ToLowerInvariant();
            if (email.Length == 0 || email.Length > 255 || email.Any(c => c > 127)) return null;
            try { return new MailAddress(email).Address == email ? email : null; }
            catch (Exception e) when (e is FormatException || e is ArgumentException) { return null; }
        }

        public static bool AccountLookupAllowed(string email, string ip)
        {
            return RegistrationOtp.Consume("checkout:account-lookup", email, ip, 30);
        }

        public async Task<CheckoutEmailResult> CheckEmailAsync(CheckoutFlow f, string email, long version, string ip)
        {
            var normalized = NormalizeEmail(email); if (normalized == null) return new CheckoutEmailResult { Error = "Email không hợp lệ." };
            if (!AccountLookupAllowed(normalized, ip)) {
                return new CheckoutEmailResult { Limited = true, Error = "Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau." };
            }
            if (version < f.EmailRevision || (version == f.EmailRevision && f.SelectedEmail != null && f.SelectedEmail != normalized))
                return new CheckoutEmailResult { Error = "Phiên email đã thay đổi. Vui lòng tải lại trang để tiếp tục." };
            f.EmailRevision = version; f.SelectedEmail = normalized; f.Email = normalized;
            await f.Verification.SelectEmailAsync(normalized);
            var registered = RegisteredAccount(normalized);
            return new CheckoutEmailResult { Status = await f.Verification.StatusAsync(normalized), Registered = registered };
        }

        public async Task<CheckoutEmailResult> SendCodeAsync(CheckoutFlow f, string email, string name, string ip)
        {
            var normalized = NormalizeEmail(email); if (normalized == null) return new CheckoutEmailResult { Error = "Email không hợp lệ." };
            if (f.SelectedEmail != normalized) return new CheckoutEmailResult { Error = "Vui lòng kiểm tra lại email trước khi gửi mã." };
            if (!AccountLookupAllowed(normalized, ip)) return new CheckoutEmailResult { Error = "Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau." };
            if (RegisteredAccount(normalized)) return new CheckoutEmailResult { Error = "Email này đã được đăng ký, vui lòng đăng nhập." };
            var err = await f.Verification.SendAsync(normalized, name, ip);
            if (err != null) return new CheckoutEmailResult { Error = err };
            f.Email = normalized;
            return new CheckoutEmailResult { Status = await f.Verification.StatusAsync(normalized) };
        }

        public async Task<CheckoutEmailResult> VerifyCodeAsync(CheckoutFlow f, string email, string code, string issue, string ip)
        {
            var normalized = NormalizeEmail(email); if (normalized == null) return new CheckoutEmailResult { Error = "Email không hợp lệ." };
            if (f.SelectedEmail != normalized) return new CheckoutEmailResult { Error = "Vui lòng kiểm tra lại email trước khi xác thực." };
            if (!AccountLookupAllowed(normalized, ip)) return new CheckoutEmailResult { Error = "Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau." };
            if (RegisteredAccount(normalized)) { var state = await f.Verification.StatusAsync(normalized); await f.Verification.InvalidateAsync(normalized, state.Issue); return new CheckoutEmailResult { Error = "Email này đã được đăng ký, vui lòng đăng nhập." }; }
            var err = await f.Verification.VerifyAsync(normalized, code, issue, ip);
            if (err != null) return new CheckoutEmailResult { Error = err };
            f.Email = normalized;
            if (RegisteredAccount(normalized)) { var state = await f.Verification.StatusAsync(normalized); await f.Verification.InvalidateAsync(normalized, state.Issue); return new CheckoutEmailResult { Error = "Email này đã được đăng ký, vui lòng đăng nhập." }; }
            return new CheckoutEmailResult { Status = await f.Verification.StatusAsync(normalized) };
        }

        public void RefreshAddresses(CheckoutFlow f, long? added)
        {
            f.Addresses = new AddressService().List(f.UserId.Value);
            if (!added.HasValue) return;
            var item = f.Addresses.SingleOrDefault(x => x.Id == added.Value && AddressService.Usable(x));
            if (item != null) SelectAddress(f, item);
        }

        private CheckoutQuote CurrentQuote(CheckoutFlow f)
        {
            return f.Quote.Lines.Any(x => x.CartItemId.HasValue)
                ? quotes.Cart(f.UserId.Value, f.Quote.Lines.Select(x => x.CartItemId.Value).ToArray())
                : quotes.BuyNow(f.Quote.Lines[0].BookId, f.Quote.Lines[0].Quantity);
        }

        private void VerifyCurrentQuote(CheckoutFlow f) {
            var fresh = CurrentQuote(f);
            if(fresh.Lines.Count!=f.Quote.Lines.Count || fresh.Lines.Any(x=>!f.Quote.Lines.Any(y=>y.BookId==x.BookId && y.CartItemId==x.CartItemId && y.Quantity==x.Quantity && y.UnitPrice==x.UnitPrice)))
                throw new VoucherException("Sản phẩm hoặc giá đã thay đổi. Vui lòng mở lại thanh toán.");
        }

        private void ApplyVoucher(CheckoutFlow f, string code)
        {
            var voucher = vouchers.Validate(f.UserId.Value, code, f.Quote.Subtotal);
            f.VoucherCode = voucher.Code;
            f.VoucherDiscount = voucher.Discount;
        }

        private static void ClearVoucher(CheckoutFlow f)
        {
            f.VoucherCode = null;
            f.VoucherDiscount = 0;
        }

        public string RefreshVoucher(CheckoutFlow f)
        {
            try
            {
                VerifyCurrentQuote(f);
                f.VoucherDiscount = vouchers.Validate(f.UserId.Value, f.VoucherCode, f.Quote.Subtotal).Discount;
                return null;
            }
            catch (InvalidOperationException ex)
            {
                ClearVoucher(f);
                return ex is VoucherException ? ex.Message : "Sản phẩm đã thay đổi. Vui lòng kiểm tra lại trước khi áp dụng mã.";
            }
        }

        public IList<VoucherCard> Voucher(CheckoutFlow f, string operation, string code, string ip)
        {
            if (operation == "remove") { ClearVoucher(f); return null; }
            if (operation != "apply" && operation != "choices" && operation != "preview")
                throw new VoucherException("Yêu cầu không hợp lệ.");
            if (operation == "apply" && string.IsNullOrWhiteSpace(code))
                throw new VoucherException("Vui lòng nhập mã giảm giá.");
            try
            {
                VerifyCurrentQuote(f);
                if (operation == "choices") return vouchers.List(f.UserId.Value, f.Quote.Subtotal);
                if (operation == "apply" && !RegistrationOtp.Consume("voucher-apply", f.UserId.Value.ToString(), ip ?? "", 30))
                    throw new VoucherException("Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.");
                var selected = operation == "apply" ? code : f.VoucherCode;
                if (!string.IsNullOrEmpty(selected)) ApplyVoucher(f, selected);
                return null;
            }
            catch (InvalidOperationException ex)
            {
                if (operation == "preview") ClearVoucher(f);
                if (ex is VoucherException) throw;
                throw new VoucherException("Sản phẩm đã thay đổi. Vui lòng mở lại thanh toán.");
            }
        }

        public List<string> ValidateDelivery(CheckoutFlow f, bool addressConfirmed, string ip)
        {
            var errors = new List<string>();
            var name = f.Name;
            var email = f.Email;
            var phone = f.Phone;
            var city = f.City;
            var ward = f.Ward;
            var address = f.Address;
            var selectedAddressId = f.SelectedAddressId;
            if(selectedAddressId.HasValue && !addressConfirmed) errors.Add("Vui lòng xác nhận địa chỉ đã gồm phường hoặc xã trước khi đặt hàng.");
            var joined = ShippingAddress(f);
            bool validEmail;
            try { validEmail = new MailAddress(email).Address == email && email.Length <= 255; } catch (Exception e) when (e is FormatException || e is ArgumentException) { validEmail = false; }
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || !validEmail ||
                !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^(0[0-9]{9}|\+84[0-9]{9})$") ||
                city.Length == 0 || (!selectedAddressId.HasValue && ward.Length == 0) || address.Length == 0 || joined.Length > 512 ||
                (name + city + ward + address).Any(char.IsControl)) errors.Add("Vui lòng kiểm tra họ tên, email, số điện thoại Việt Nam và địa chỉ giao hàng.");
            if (!f.UserId.HasValue && (!string.Equals(f.SelectedEmail, email, StringComparison.Ordinal) || !string.Equals(f.Verification.VerifiedEmail, email, StringComparison.Ordinal)))
                errors.Add("Vui lòng xác thực email người nhận trước khi đặt hàng.");
            if (!f.UserId.HasValue && validEmail) {
                if (!AccountLookupAllowed(email, ip)) errors.Add("Bạn đã vượt giới hạn kiểm tra email. Vui lòng thử lại sau.");
                else if (RegisteredAccount(email)) errors.Add("Email này đã được đăng ký, vui lòng đăng nhập.");
            }
            if (f.UserId.HasValue) using (var db = open()) {
                var accountEmail = db.Users.Where(x => x.UserId == f.UserId.Value && x.IsActive).Select(x => x.Email).SingleOrDefault();
                if (accountEmail == null || !string.Equals(accountEmail.Trim(), email, StringComparison.OrdinalIgnoreCase))
                    errors.Add("Vui lòng sử dụng email của tài khoản đang đăng nhập.");
            }
            return errors;
        }

        private static string ShippingAddress(CheckoutFlow f)
        {
            return f.Address + (f.SelectedAddressId.HasValue ? "" : ", " + f.Ward) + ", " + f.City;
        }

        // Commit first. A failure reading the receipt or delivering email must not retry the order.
        public async Task<string> PlaceAsync(CheckoutFlow f)
        {
            f.OrderId = new CheckoutOrderService().Place(f.OrderCode, f.UserId, f.Quote,
                f.Name, f.Email, f.Phone, ShippingAddress(f), f.SelectedAddressId,
                f.SelectedAddressVersion, f.Address, f.City, f.VoucherCode, f.VoucherDiscount);
            try
            {
                using (var db = open())
                {
                    var saved = db.Orders.Where(x => x.OrderId == f.OrderId.Value &&
                        x.OrderCode == f.OrderCode && x.UserId == f.UserId)
                        .Select(x => new { x.CreatedAtUtc, x.Subtotal, x.DiscountTotal, x.ShippingFee }).Single();
                    f.OrderCreatedAtUtc = saved.CreatedAtUtc;
                    f.OrderSubtotal = saved.Subtotal;
                    f.OrderDiscount = saved.DiscountTotal;
                    f.OrderShipping = saved.ShippingFee;
                    var savedCode = (from r in db.CouponRedemptions join c in db.Coupons on r.CouponId equals c.CouponId
                                     where r.OrderId == f.OrderId.Value && r.UserId == f.UserId select c.Code).SingleOrDefault();
                    f.OrderVoucherCode = savedCode == null ? null : (f.VoucherCode ?? savedCode);
                }
            }
            catch (Exception) { return "Đơn hàng đã được tạo; chưa thể lấy thông tin để gửi email xác nhận."; }
            try
            {
                await EmailService.SendOrderConfirmationAsync(new OrderEmailDetails { OrderCode = f.OrderCode, CreatedAtUtc = f.OrderCreatedAtUtc,
                    BuyerName = f.Name, BuyerEmail = f.Email, OrderStatus = "Chờ xác nhận", PaymentStatus = "Chưa thanh toán",
                    PaymentMethod = "Thanh toán khi nhận hàng", Subtotal = f.OrderSubtotal, Discount=f.OrderDiscount, ShippingFee = f.OrderShipping, VoucherCode=f.OrderVoucherCode,
                    Lines = f.Quote.Lines.Select(x => new OrderEmailLine { Title = x.Title, Quantity = x.Quantity, UnitPrice = x.UnitPrice }).ToList() });
                return "Email xác nhận đã được gửi.";
            }
            catch (Exception)
            {
                System.Diagnostics.Trace.TraceWarning("Could not send order confirmation email.");
                return "Đơn hàng đã được tạo; chưa gửi được email xác nhận.";
            }
        }

        public string Recover(CheckoutFlow f, InvalidOperationException error, out bool removeVoucher)
        {
            var priceChanged = error.Message.StartsWith("Giá sách đã thay đổi", StringComparison.Ordinal);
            removeVoucher = error is VoucherException || priceChanged;
            if (removeVoucher) ClearVoucher(f);
            if (f.UserId.HasValue && f.SelectedAddressId.HasValue &&
                error.Message.StartsWith("Địa chỉ đã thay đổi", StringComparison.Ordinal))
            {
                f.SelectedAddressId = null;
                f.SelectedAddressVersion = null;
                RefreshAddresses(f, null);
            }
            if (!priceChanged) return error.Message;
            try
            {
                f.Quote = CurrentQuote(f);
                return "Giá đã thay đổi. Vui lòng xem tổng tiền mới và xác nhận lại.";
            }
            catch (InvalidOperationException) { return "Sản phẩm đã thay đổi, vui lòng chọn lại."; }
        }
    }
}
