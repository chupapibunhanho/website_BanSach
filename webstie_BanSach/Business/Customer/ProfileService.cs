using System;
using System.Linq;
using System.Text.RegularExpressions;
using webstie_BanSach.Models;
using webstie_BanSach.ViewModels;

namespace webstie_BanSach.Business.Customer
{
    public sealed class ProfileService
    {
        public static string NormalizeName(string name) { return Regex.Replace((name ?? "").Trim(), @"\s+", " "); }
        public ProfileViewModel Get(long userId) {
            using (var db = new DatabaseDataContext())
                return (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId
                        where u.UserId == userId && u.IsActive && r.RoleName == "CUSTOMER"
                        select new ProfileViewModel { FullName = u.FullName, OriginalName = u.FullName, Email = u.Email, CreatedAtUtc = u.CreatedAtUtc }).SingleOrDefault();
        }
        public bool UpdateName(long userId, string name) {
            using (var db = new DatabaseDataContext()) {
                var current = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId
                               where u.UserId == userId && u.IsActive && r.RoleName == "CUSTOMER"
                               select u.FullName).SingleOrDefault();
                if (current == null) throw new InvalidOperationException("Account unavailable.");
                if (string.Equals(NormalizeName(current), name, StringComparison.Ordinal)) return false;
                var changed = db.ExecuteCommand("UPDATE dbo.Users SET FullName = {0} WHERE UserId = {1} AND IsActive = 1 AND FullName = {2} AND EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId = dbo.Users.RoleId AND r.RoleName = {3})", name, userId, current, "CUSTOMER");
                if (changed != 1) throw new InvalidOperationException("Account changed concurrently.");
                return true;
            }
        }
    }
}
