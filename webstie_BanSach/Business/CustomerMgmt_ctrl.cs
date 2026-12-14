using System;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public sealed class CustomerMgmt_ctrl : AdminList
    {
        protected override IQueryable<ManagementRow> Rows(DatabaseDataContext db, AdminQuery filter)
        {
            return db.Users.Where(u => u.Role.RoleName == "CUSTOMER")
                .Select(u => new ManagementRow { Id = u.UserId, Code = u.Email, Label = u.FullName, Active = u.IsActive });
        }

        public object Profile(long id, bool edit, int page, int addressPage)
        {
            using (var db = new DatabaseDataContext())
            {
                db.ObjectTrackingEnabled = false;
                var user = db.Users.Where(u => u.UserId == id && u.Role.RoleName == "CUSTOMER")
                    .Select(u => new { u.Email, u.FullName, u.IsActive, u.CreatedAtUtc }).SingleOrDefault();
                if (user == null || edit) return user;
                var addresses = db.Addresses.Where(a => a.UserId == id && !a.IsDeleted)
                    .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.UpdatedAtUtc).ThenBy(a => a.AddressId);
                var orders = db.Orders.Where(o => o.UserId == id).OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.OrderId);
                int total = orders.Count(), count = addresses.Count();
                page = Math.Max(1, Math.Min(page, (total + 9) / 10));
                addressPage = Math.Max(1, Math.Min(addressPage, (count + 9) / 10));
                return new {
                    User = user, Total = total, AddressCount = count, Page = page, AddressPage = addressPage,
                    Addresses = addresses.Skip((addressPage - 1) * 10).Take(10).Select(a => new {
                        a.RecipientName, a.PhoneNumber, a.IsDefault, a.AddressLine1, a.City, a.PostalCode
                    }).ToList(),
                    Orders = orders.Skip((page - 1) * 10).Take(10).Select(o => new {
                        o.OrderId, o.OrderCode, o.CreatedAtUtc, o.BuyerPhone, o.GrandTotal, o.StatusCode, o.PaymentStatusCode
                    }).ToList()
                };
            }
        }

        public bool Update(long id, string email, string fullName, bool? active)
        {
            email = (email ?? "").Trim();
            fullName = (fullName ?? "").Trim();
            if (!active.HasValue || fullName.Length == 0 || fullName.Length > 128 || email.Length > 255 ||
                !System.Text.RegularExpressions.Regex.IsMatch(email, @"^[!-?A-~]+@[!-?A-~]+\.[a-zA-Z]+$")) return false;
            using (var db = new DatabaseDataContext())
            {
                var user = db.Users.SingleOrDefault(u => u.UserId == id && u.Role.RoleName == "CUSTOMER");
                if (user == null || db.Users.Any(u => u.UserId != id && u.Email == email)) return false;
                user.Email = email;
                user.FullName = fullName;
                user.IsActive = active.Value;
                db.SubmitChanges();
                return true;
            }
        }

        public bool Delete(long id)
        {
            using (var db = new DatabaseDataContext())
            {
                var user = db.Users.SingleOrDefault(u => u.UserId == id && u.Role.RoleName == "CUSTOMER" && u.IsActive);
                if (user == null) return false;
                user.IsActive = false;
                db.SubmitChanges();
                return true;
            }
        }
    }
}
