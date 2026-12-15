using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    public sealed class VoucherException : InvalidOperationException { public VoucherException(string message) : base(message) { } }
    public sealed class VoucherSelection { public long UserId; public string Code; }
    public sealed class VoucherPanelModel { public bool Checkout; public string Code; public string Token; public decimal Subtotal; public decimal Discount; }
    public sealed class VoucherQuote { internal int UsedCountBefore; public long CouponId; public string Code; public string Type; public decimal Value; public decimal Discount; }
    public sealed class VoucherCard {
        public string Code { get; set; } public string Type { get; set; } public decimal Value { get; set; } public bool IsActive { get; set; }
        public int? Remaining { get; set; } public bool Used { get; set; } public DateTime? RedeemedAtUtc { get; set; }
        public bool ValidUsage { get; set; }
        public decimal? AmountApplied { get; set; } public string OrderCode { get; set; } public decimal Discount { get; set; }
        public string Status { get; set; }
    }
    public sealed class VoucherService
    {
        public static string Normalize(string code) {
            code=(code ?? "").Trim();
            if(code.Length==0 || code.Length>30 || code.Any(c=>c>127 || char.IsControl(c))) throw new VoucherException("Mã giảm giá không hợp lệ.");
            // Preserve the stored code's case; SQL Server's collation decides case sensitivity.
            return code;
        }
        public static decimal Calculate(string type, decimal value, decimal subtotal) {
            type=(type ?? "").ToUpperInvariant();
            if(subtotal<0 || value<=0 || (type!="PERCENT" && type!="AMOUNT") || (type=="PERCENT" && value>100)) throw new VoucherException("Mã giảm giá không hợp lệ.");
            var discount=type=="PERCENT" ? subtotal*value/100m : value;
            return Math.Min(subtotal,decimal.Round(discount,2,MidpointRounding.AwayFromZero));
        }
        internal static void EnsureEligible(bool isActive, bool usedByCustomer, int usedCount, int liveUses, int? maxUses) {
            if(!isActive) throw new VoucherException("Mã giảm giá không còn hoạt động.");
            if(usedByCustomer) throw new VoucherException("Bạn đã sử dụng mã giảm giá này.");
            if(usedCount < liveUses) throw new VoucherException("Lượt dùng mã không khớp. Cần đối soát.");
            if(usedCount<0 || (maxUses.HasValue && usedCount>=maxUses.Value)) throw new VoucherException("Mã giảm giá đã hết lượt sử dụng.");
        }

        public VoucherQuote Validate(long userId,string code,decimal subtotal) { using(var db=new DatabaseDataContext()) return Validate(db,userId,code,subtotal,false); }
        public VoucherQuote Validate(DatabaseDataContext db,long userId,string code,decimal subtotal,bool lockCoupon) {
            code=Normalize(code);
            if(subtotal<=0) throw new VoucherException("Vui lòng chọn sản phẩm hợp lệ trước khi áp dụng mã.");
            if(lockCoupon) {
                var locked=db.ExecuteQuery<long>("SELECT CouponId FROM dbo.Coupons WITH (UPDLOCK,HOLDLOCK) WHERE Code={0}",code).ToList();
                if(locked.Count!=1) throw new VoucherException("Mã giảm giá không hợp lệ.");
            }
            var coupon = db.Coupons.Where(c => c.Code == code).Select(c => new {
                c.CouponId, c.Code, c.Type, c.Value, c.IsActive, c.MaxUses, c.UsedCount,
                UsedByCustomer = c.CouponRedemptions.Any(r => r.UserId == userId),
                LiveUses = c.CouponRedemptions.Count(r => !r.ReleasedAt.HasValue && r.Order.StatusCode != "CANCELLED")
            }).SingleOrDefault();
            if(coupon==null) throw new VoucherException("Mã giảm giá không hợp lệ.");
            EnsureEligible(coupon.IsActive, coupon.UsedByCustomer, coupon.UsedCount, coupon.LiveUses, coupon.MaxUses);
            return new VoucherQuote {UsedCountBefore=coupon.UsedCount,CouponId=coupon.CouponId,Code=coupon.Code,Type=coupon.Type,Value=coupon.Value,Discount=Calculate(coupon.Type,coupon.Value,subtotal)};
        }
        public IList<VoucherCard> List(long userId,decimal subtotal) {
            using(var db=new DatabaseDataContext()) {
                var cards = db.Coupons.Where(c => c.IsActive).Select(c => new VoucherCard {
                    Code = c.Code, Type = c.Type, Value = c.Value, IsActive = c.IsActive,
                    ValidUsage = c.UsedCount >= c.CouponRedemptions.Count(r => !r.ReleasedAt.HasValue && r.Order.StatusCode != "CANCELLED"),
                    Remaining = c.MaxUses - c.UsedCount
                }).ToList();
                var history=(from r in db.CouponRedemptions join c in db.Coupons on r.CouponId equals c.CouponId join o in db.Orders on r.OrderId equals o.OrderId
                             where r.UserId==userId && o.UserId==userId select new {c.Code,c.Type,c.Value,c.IsActive,r.RedeemedAtUtc,r.AmountApplied,o.OrderCode}).ToList();
                foreach(var h in history) { var card=cards.FirstOrDefault(c=>c.Code==h.Code); if(card==null) {card=new VoucherCard {Code=h.Code,Type=h.Type,Value=h.Value,IsActive=h.IsActive};cards.Add(card);} card.Used=true;card.RedeemedAtUtc=h.RedeemedAtUtc;card.AmountApplied=h.AmountApplied;card.OrderCode=h.OrderCode; }
                foreach(var card in cards) {card.Status=card.Used?"Đã sử dụng":!card.IsActive?"Ngừng hoạt động":!card.ValidUsage?"Không khả dụng":card.Remaining.HasValue && card.Remaining.Value<=0?"Hết lượt":"Khả dụng"; if(card.Status=="Khả dụng" && subtotal>0)card.Discount=Calculate(card.Type,card.Value,subtotal);}
                return cards.OrderBy(c=>c.Used?1:c.Status=="Khả dụng"?0:2).ThenBy(c=>c.Code).ToList();
            }
        }
    }
}
