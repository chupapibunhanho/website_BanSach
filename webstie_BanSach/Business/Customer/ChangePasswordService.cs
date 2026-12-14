using System;
using System.Linq;
using System.Runtime.Caching;
using System.Threading.Tasks;
using webstie_BanSach.Infrastructure;
using webstie_BanSach.Models;
using webstie_BanSach.Security;

namespace webstie_BanSach.Business.Customer
{
    public enum ChangePasswordOutcome { Success, WrongPassword, InvalidPassword, SamePassword, Locked, Limited, Changed, Unavailable }
    public sealed class ChangePasswordResult
    {
        public ChangePasswordOutcome Outcome { get; set; }
        public DateTime LockedUntilUtc { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
    }
    public sealed class ChangePasswordService
    {
        // The controller revokes the HTTP session before requesting this notice.
        public async Task<bool> NotifyChangedAsync(ChangePasswordResult result)
        {
            if (result.Outcome != ChangePasswordOutcome.Success) return false;
            try
            {
                await EmailService.SendChangePasswordNoticeAsync(result.Email, result.FullName, DateTime.UtcNow);
                return true;
            }
            catch (Exception)
            {
                System.Diagnostics.Trace.TraceWarning("Change password notification delivery failed.");
                return false;
            }
        }

        private sealed class Attempt { public int Failures; public DateTime LockedUntilUtc; }
        private static readonly MemoryCache Attempts = new MemoryCache("ChangePasswordAttempts");
        private static readonly object[] Locks = Enumerable.Range(0, 128).Select(x => new object()).ToArray();
        private static string Key(long id, string ip) { return RegistrationOtp.Key("change-password\n" + id + "\n" + (ip ?? "")); }
        private static object Gate(string key) { return Locks[(key.GetHashCode() & int.MaxValue) % Locks.Length]; }
        public DateTime LockedUntil(long id, string ip) {
            var key = Key(id, ip); lock (Gate(key)) { var a = Attempts.Get(key) as Attempt; return a == null ? DateTime.MinValue : a.LockedUntilUtc; }
        }
        public ChangePasswordResult Change(long id, string ip, string oldPassword, string newPassword) {
            var key = Key(id, ip);
            lock (Gate(key)) {
                var now = DateTime.UtcNow; var attempt = Attempts.Get(key) as Attempt ?? new Attempt();
                if (attempt.LockedUntilUtc > now) return new ChangePasswordResult { Outcome = ChangePasswordOutcome.Locked, LockedUntilUtc = attempt.LockedUntilUtc };
                if (!RegistrationOtp.Consume("change-password-request", id.ToString(System.Globalization.CultureInfo.InvariantCulture), ip ?? "", 30))
                    return new ChangePasswordResult { Outcome = ChangePasswordOutcome.Limited };
                using (var db = new DatabaseDataContext()) {
                    var user = (from u in db.Users join role in db.Roles on u.RoleId equals role.RoleId
                                where u.UserId == id && u.IsActive && role.RoleName == "CUSTOMER"
                                select new { u.Password, u.Email, u.FullName, u.RoleId }).SingleOrDefault();
                    if (user == null) return new ChangePasswordResult { Outcome = ChangePasswordOutcome.Unavailable };
                    if (!PasswordHash.Verify(user.Password, oldPassword)) {
                        attempt.Failures++;
                        if (attempt.Failures % 5 == 0) attempt.LockedUntilUtc = now.AddMinutes(attempt.Failures == 5 ? 5 : attempt.Failures == 10 ? 15 : 30);
                        Attempts.Set(key, attempt, DateTimeOffset.UtcNow.AddHours(24));
                        return new ChangePasswordResult { Outcome = attempt.LockedUntilUtc > now ? ChangePasswordOutcome.Locked : ChangePasswordOutcome.WrongPassword, LockedUntilUtc = attempt.LockedUntilUtc };
                    }
                    if (!PasswordPolicy.IsValid(newPassword, user.Email, user.FullName)) return new ChangePasswordResult { Outcome = ChangePasswordOutcome.InvalidPassword };
                    if (AuthSessions.FixedTimeEquals(oldPassword, newPassword)) return new ChangePasswordResult { Outcome = ChangePasswordOutcome.SamePassword };
                    var replacement = PasswordHash.Create(newPassword);
                    var updated = db.ExecuteCommand("UPDATE dbo.Users SET Password={0} WHERE UserId={1} AND IsActive=1 AND RoleId={2} AND EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId=dbo.Users.RoleId AND r.RoleName='CUSTOMER') AND ((Password COLLATE Latin1_General_100_BIN2 = {3} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Password)=DATALENGTH({3})) OR (Password IS NULL AND {3} IS NULL)) AND Email COLLATE Latin1_General_100_BIN2 = {4} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Email)=DATALENGTH(CONVERT(varchar(255),{4})) AND FullName COLLATE Latin1_General_100_BIN2 = {5} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(FullName)=DATALENGTH({5})", replacement, id, user.RoleId, user.Password, user.Email, user.FullName);
                    if (updated != 1) return new ChangePasswordResult { Outcome = ChangePasswordOutcome.Changed };
                    Attempts.Remove(key);
                    return new ChangePasswordResult { Outcome = ChangePasswordOutcome.Success, Email = user.Email, FullName = user.FullName };
                }
            }
        }
    }
}
