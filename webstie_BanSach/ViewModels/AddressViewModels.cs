using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace webstie_BanSach.ViewModels
{
    public sealed class AddressItem
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Line { get; set; }
        public string City { get; set; }
        public string PostalCode { get; set; }
        public bool IsDefault { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public string Version { get; set; }
    }
    public sealed class AddressRequest
    {
        public long? AddressId { get; set; }
        public string Version { get; set; }
        [Required(ErrorMessage="Vui lòng nhập họ tên người nhận.")][StringLength(128)] public string RecipientName { get; set; }
        [Required(ErrorMessage="Vui lòng nhập số điện thoại.")][StringLength(20)] public string PhoneNumber { get; set; }
        [Required(ErrorMessage="Vui lòng nhập tỉnh hoặc thành phố.")][StringLength(100)] public string City { get; set; }
        public string Ward { get; set; }
        [Required(ErrorMessage="Vui lòng nhập địa chỉ.")][StringLength(255)] public string AddressLine1 { get; set; }
        [StringLength(20)] public string PostalCode { get; set; }
        public bool IsDefault { get; set; }
        public bool FromCheckout { get; set; }
    }
    public sealed class AddressListViewModel { public IList<AddressItem> Items { get; set; } }
}
