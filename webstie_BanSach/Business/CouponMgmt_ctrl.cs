using System;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public sealed class CouponMgmt_ctrl : AdminList
    {
        protected override IQueryable<ManagementRow> Rows(DatabaseDataContext db, AdminQuery filter)
        {
            var coupons = db.Coupons.AsQueryable();
            if (filter.Kind == "PERCENT" || filter.Kind == "AMOUNT") coupons = coupons.Where(c => c.Type == filter.Kind);
            return coupons.Select(c => new ManagementRow {
                Id = c.CouponId, Code = c.Code, Label = c.Type, Amount = c.Value,
                Limit = c.MaxUses, Used = c.UsedCount, Active = c.IsActive
            });
        }

        public bool Save(long id, string code, string label, decimal amount, int? limit, bool active)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(code ?? "", @"^[A-Za-z0-9_-]{1,30}$") || (label != "PERCENT" && label != "AMOUNT")
                || amount <= 0 || amount >= 10000000000m || (label == "PERCENT" && amount > 100)
                || limit < 0 || Decimal.Round(amount,2) != amount) return false;
            using (var db = new DatabaseDataContext())
            {
                if (db.Coupons.Any(c => c.Code == code && c.CouponId != id)) return false;
                if (id == 0)
                {
                    db.Coupons.InsertOnSubmit(new Coupon { Code = code, Type = label, Value = amount,
                        MaxUses = limit, IsActive = active, UsedCount = 0, CreatedAtUtc = DateTime.UtcNow });
                    db.SubmitChanges();
                    return true;
                }
                // Recheck redemptions and usage in the same conditional update.
                return db.ExecuteCommand(@"UPDATE Coupons SET Code={0},Type={1},Value={2},MaxUses=NULLIF({3},-1),IsActive={4}
                    WHERE CouponId={5} AND ({3}=-1 OR UsedCount<={3})
                    AND ((Code={0} AND Type={1} AND Value={2}) OR NOT EXISTS
                    (SELECT 1 FROM CouponRedemptions WHERE CouponId={5}))", code, label, amount, limit ?? -1, active, id) == 1;
            }
        }
    }
}
