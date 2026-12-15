using System.Data.Linq.Mapping;

namespace webstie_BanSach.Models
{
    public partial class PaymentMethod
    {
        private bool _adminIsActive;

        [Column(DbType = "Bit NOT NULL", CanBeNull = false)]
        public bool IsActive
        {
            get => _adminIsActive;
            set
            {
                if (_adminIsActive == value) return;
                SendPropertyChanging();
                _adminIsActive = value;
                SendPropertyChanged(nameof(IsActive));
            }
        }
    }

    public partial class CouponRedemption
    {
        [Column(DbType = "DateTime2", CanBeNull = true)]
        public System.DateTime? ReleasedAt { get; set; }
    }

    public partial class Category
    {
        private int? _adminParentId;

        [Column(DbType = "Int", CanBeNull = true)]
        public int? ParentId
        {
            get => _adminParentId;
            set
            {
                if (_adminParentId == value) return;
                SendPropertyChanging();
                _adminParentId = value;
                SendPropertyChanged(nameof(ParentId));
            }
        }
    }
}
