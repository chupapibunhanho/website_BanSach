using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;
using webstie_BanSach.Security;

namespace webstie_BanSach.Business.Customer
{
    internal static class Account_ctrl
    {
        internal sealed class AccountInfo
        {
            public long UserId;
            public int RoleId;
            public string RoleName, FullName, Email, Password;
            public bool IsActive;
        }

        public static AccountInfo Authenticate(string email, string password)
        {
            using (var db = new DatabaseDataContext())
            {
                var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId
                            where u.Email == email
                            select new AccountInfo { UserId = u.UserId, Password = u.Password,
                                IsActive = u.IsActive, RoleName = r.RoleName }).FirstOrDefault();
                if (!PasswordHash.Verify(user == null ? "" : user.Password, password) || user == null || !user.IsActive)
                    return null;
                return string.Equals(user.RoleName, "ADMIN", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(user.RoleName, "CUSTOMER", StringComparison.OrdinalIgnoreCase) ? user : null;
            }
        }

        public static bool EmailTaken(string email)
        {
            using (var db = new DatabaseDataContext())
                return db.Users.Any(u => u.Email.ToLower() == email);
        }

        public static bool Register(PendingRegistration p)
        {
            using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
            using (var db = new DatabaseDataContext()) {
                if (db.Users.Any(u => u.Email.ToLower() == p.Email)) return false;
                var role = db.Roles.FirstOrDefault(r => r.RoleName == "CUSTOMER");
                if (role == null) throw new InvalidOperationException();
                db.Users.InsertOnSubmit(new webstie_BanSach.Models.User { FullName = p.FullName, Email = p.Email, Password = p.PasswordHash, RoleId = role.RoleId, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
                db.SubmitChanges(); scope.Complete();
                return true;
            }
        }

        public static AccountInfo ResetAccount(string email)
        {
            using (var db = new DatabaseDataContext())
                return (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId
                        where u.Email == email && u.IsActive && r.RoleName == "CUSTOMER"
                        select new AccountInfo { UserId = u.UserId, RoleId = u.RoleId, Email = u.Email,
                            FullName = u.FullName, Password = u.Password }).FirstOrDefault();
        }

        public static bool ValidResetGrant(PasswordResetSession p) { return p != null && PasswordResetOtp.Get(p.Token) == p && p.Verified && p.UserId.HasValue && p.ResetUntilUtc > DateTime.UtcNow; }

        // null = expired grant, empty = success, otherwise a validation message.
        public static string ResetPassword(PasswordResetSession p, string password)
        {
            using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
            using (var db = new DatabaseDataContext()) {
                var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId where u.UserId == p.UserId.Value && u.IsActive && u.RoleId == p.RoleId && r.RoleName == "CUSTOMER" select new { u.UserId, u.Email, u.FullName, u.Password }).FirstOrDefault();
                if (user == null || !string.Equals(user.Email, p.DeliveryEmail, StringComparison.OrdinalIgnoreCase) || !AuthSessions.FixedTimeEquals(PasswordResetOtp.Fingerprint(user.Password), p.PasswordFingerprint)) return null;
                if (!PasswordPolicy.IsValid(password, user.Email, user.FullName)) return "Mật khẩu cần 8–255 ký tự, gồm chữ hoa, chữ thường, chữ số, ký tự đặc biệt và không dùng mật khẩu phổ biến hoặc thông tin tài khoản.";
                else if (PasswordHash.Verify(user.Password, password)) return "Mật khẩu mới phải khác mật khẩu hiện tại.";
                var replacement = PasswordHash.Create(password);
                if (!ValidResetGrant(p)) return null;
                var updated = db.ExecuteCommand("UPDATE dbo.Users SET Password={0} WHERE UserId={1} AND IsActive=1 AND RoleId={2} AND Email COLLATE Latin1_General_100_BIN2 = {4} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Email)=DATALENGTH(CONVERT(varchar(255),{4})) AND EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId=dbo.Users.RoleId AND r.RoleName='CUSTOMER') AND ((Password COLLATE Latin1_General_100_BIN2 = {3} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Password)=DATALENGTH({3})) OR (Password IS NULL AND {3} IS NULL))", replacement, p.UserId.Value, p.RoleId, user.Password, user.Email);
                if (updated != 1 || !ValidResetGrant(p)) return null;
                scope.Complete();
                return "";
            }
        }
    }
}
