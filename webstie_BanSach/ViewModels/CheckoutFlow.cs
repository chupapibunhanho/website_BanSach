using System;
using System.Collections.Generic;
using webstie_BanSach.Business.Customer;
using webstie_BanSach.Security;

namespace webstie_BanSach.ViewModels
{
    public sealed class CheckoutFlow
    {
        public string Token, OrderCode, Email, Name, Phone, City, Ward, Address;
        public long? UserId;
        public DateTime ExpiresUtc;
        public DateTime OrderCreatedAtUtc;
        public CheckoutQuote Quote;
        public CheckoutEmailVerification Verification;
        public long? OrderId;
        public long EmailRevision;
        public string SelectedEmail;
        public IList<AddressItem> Addresses;
        public long? SelectedAddressId;
        public string SelectedAddressVersion;
        public string VoucherCode, OrderVoucherCode;
        public decimal VoucherDiscount, OrderSubtotal, OrderDiscount, OrderShipping;
    }
}
