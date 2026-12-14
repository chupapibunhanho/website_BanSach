using System;
using System.Linq;
using System.Runtime.Caching;
using System.Threading.Tasks;
using System.Transactions;
using webstie_BanSach.Models;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;
using webstie_BanSach.ViewModels;
using webstie_BanSach.Infrastructure;

namespace webstie_BanSach.Business.Customer
{
    public sealed class LoginResult
    {
        public long UserId { get; internal set; }
        public string RoleName { get; internal set; }
        internal string Password { get; set; }
        public AuthSessions.AttemptStatus Failure { get; internal set; }
    }

    public sealed class RegistrationStart
    {
        public PendingRegistration Pending { get; internal set; }
        public string Error { get; internal set; }
        public string Field { get; internal set; } = "";
    }

    public sealed class RegistrationResult
    {
        public string CodeError { get; internal set; }
        public bool Duplicate { get; internal set; }
    }

    public enum ResetOutcome { Success, Expired, WeakPassword, SamePassword }

    public sealed class AccountService
    {
        private readonly Func<DatabaseDataContext> open;
        public AccountService() : this(() => new DatabaseDataContext()) { }
        public AccountService(Func<DatabaseDataContext> open)
        {
            this.open = open ?? throw new ArgumentNullException(nameof(open));
        }

        public LoginResult Login(LoginViewModel model, string ip)
        {
            lock (AuthSessions.AttemptLock(model.Email, ip))
            {
                var status = AuthSessions.Status(model.Email, ip);
                if (status.Locked) return new LoginResult { Failure = status };

                using (var db = open())
                {
                    var user = (from u in db.Users join role in db.Roles on u.RoleId equals role.RoleId
                                where u.Email == model.Email select new { u.UserId, u.Password, u.IsActive, role.RoleName }).FirstOrDefault();
                    var passwordMatches = PasswordHash.Verify(user == null ? "" : user.Password, model.Password);
                    var roleName = user == null ? "" : user.RoleName;
                    var allowed = RolePermissions.Known(roleName);

                    if (user == null || !passwordMatches || !user.IsActive || !allowed)
                        return new LoginResult { Failure = AuthSessions.Failed(model.Email, ip) };

                    AuthSessions.Succeeded(model.Email, ip);
                    return new LoginResult { UserId = user.UserId, Password = user.Password, RoleName = roleName };
                }
            }
        }

        private static readonly object RegistrationSync = new object();
        private static readonly MemoryCache RegistrationAttempts = new MemoryCache("RegistrationAttempts");
        public static bool RegistrationAllowed(string ip)
        {
            lock (RegistrationSync) {
                var key = ip ?? ""; var count = (int?)(RegistrationAttempts.Get(key)) ?? 0;
                if (count >= 10) return false;
                if (count == 0) RegistrationAttempts.Set(key, 1, DateTimeOffset.UtcNow.AddMinutes(15));
                else { var policy = new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(15) }; RegistrationAttempts.Set(key, count + 1, policy); }
                return true;
            }
        }

        public async Task<RegistrationStart> RegisterAsync(RegisterViewModel model, string ip, PendingRegistration previous)
        {
            using (var db = open())
            {
                if (db.Users.Any(u => u.Email.ToLower() == model.Email))
                    return new RegistrationStart { Field = "Email", Error = "Email này không thể sử dụng." };
            }
            var pending = RegistrationOtp.Create(model.Email, model.FullName, PasswordHash.Create(model.Password), ip);
            if (pending == null)
                return new RegistrationStart { Error = "Hiện có quá nhiều yêu cầu. Vui lòng thử lại sau." };
            var error = await RegistrationOtp.SendAsync(pending, ip);
            if (error != null)
            {
                RegistrationOtp.Remove(pending);
                return new RegistrationStart { Error = error };
            }
            if (previous != null)
            {
                await previous.Gate.WaitAsync();
                try { RegistrationOtp.Remove(previous); }
                finally { previous.Gate.Release(); }
            }
            return new RegistrationStart { Pending = pending };
        }

        public async Task<RegistrationResult> VerifyRegistrationAsync(PendingRegistration p, string code, string ip)
        {
            await p.Gate.WaitAsync();
            try
            {
                var error = RegistrationOtp.CheckLocked(p, code, ip);
                if (error != null) return new RegistrationResult { CodeError = error };
                try
                {
                    using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                    using (var db = open()) {
                        if (db.Users.Any(u => u.Email.ToLower() == p.Email)) { RegistrationOtp.Remove(p); return new RegistrationResult { Duplicate = true }; }
                        var role = db.Roles.FirstOrDefault(r => r.RoleName == "CUSTOMER");
                        if (role == null) throw new InvalidOperationException();
                        db.Users.InsertOnSubmit(new User { FullName = p.FullName, Email = p.Email, Password = p.PasswordHash, RoleId = role.RoleId, IsActive = true, CreatedAtUtc = DateTime.UtcNow });
                        db.SubmitChanges(); scope.Complete();
                    }
                }
                catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                {
                    RegistrationOtp.Remove(p);
                    return new RegistrationResult { Duplicate = true };
                }
                RegistrationOtp.Remove(p);
                return new RegistrationResult();
            }
            finally { p.Gate.Release(); }
        }

        public PasswordResetSession StartReset(string email)
        {
            long? userId = null; int roleId = 0; string name = "bạn", fingerprint = null, deliveryEmail = null;
            try { using (var db = open()) {
                var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId where u.Email == email && u.IsActive && r.RoleName == "CUSTOMER" select new { u.UserId, u.RoleId, u.FullName, u.Email, u.Password }).FirstOrDefault();
                if (user != null) { userId = user.UserId; roleId = user.RoleId; name = user.FullName; deliveryEmail = user.Email; fingerprint = PasswordResetOtp.Fingerprint(user.Password); }
            } } catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is InvalidOperationException) { System.Diagnostics.Trace.TraceWarning("Password reset account lookup failed."); }
            return PasswordResetOtp.Create(email, deliveryEmail, name, userId, roleId, fingerprint);
        }

        public static bool ValidResetGrant(PasswordResetSession p) { return p != null && PasswordResetOtp.Get(p.Token) == p && p.Verified && p.UserId.HasValue && p.ResetUntilUtc > DateTime.UtcNow; }

        public async Task<ResetOutcome> ResetPasswordAsync(PasswordResetSession p, string password)
        {
            await p.Gate.WaitAsync();
            try
            {
                if (!ValidResetGrant(p)) return ResetOutcome.Expired;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable }))
                using (var db = open()) {
                    var user = (from u in db.Users join r in db.Roles on u.RoleId equals r.RoleId where u.UserId == p.UserId.Value && u.IsActive && u.RoleId == p.RoleId && r.RoleName == "CUSTOMER" select new { u.UserId, u.Email, u.FullName, u.Password }).FirstOrDefault();
                    if (user == null || !string.Equals(user.Email, p.DeliveryEmail, StringComparison.OrdinalIgnoreCase) || !AuthSessions.FixedTimeEquals(PasswordResetOtp.Fingerprint(user.Password), p.PasswordFingerprint)) return Expire(p);
                    if (!PasswordPolicy.IsValid(password, user.Email, user.FullName)) return ResetOutcome.WeakPassword;
                    else if (PasswordHash.Verify(user.Password, password)) return ResetOutcome.SamePassword;
                    var replacement = PasswordHash.Create(password);
                    if (!ValidResetGrant(p)) return Expire(p);
                    var updated = db.ExecuteCommand("UPDATE dbo.Users SET Password={0} WHERE UserId={1} AND IsActive=1 AND RoleId={2} AND Email COLLATE Latin1_General_100_BIN2 = {4} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Email)=DATALENGTH(CONVERT(varchar(255),{4})) AND EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId=dbo.Users.RoleId AND r.RoleName='CUSTOMER') AND ((Password COLLATE Latin1_General_100_BIN2 = {3} COLLATE Latin1_General_100_BIN2 AND DATALENGTH(Password)=DATALENGTH({3})) OR (Password IS NULL AND {3} IS NULL))", replacement, p.UserId.Value, p.RoleId, user.Password, user.Email);
                    if (updated != 1 || !ValidResetGrant(p)) return Expire(p);
                    scope.Complete();
                }
                PasswordResetOtp.Remove(p);
                try { await EmailService.SendPasswordChangedAsync(p.DeliveryEmail, p.FullName, DateTime.UtcNow); }
                catch (Exception) { System.Diagnostics.Trace.TraceWarning("Password change notification delivery failed."); }
                return ResetOutcome.Success;
            }
            finally { p.Gate.Release(); }
        }

        private static ResetOutcome Expire(PasswordResetSession p)
        {
            PasswordResetOtp.Remove(p);
            return ResetOutcome.Expired;
        }
    }
}
