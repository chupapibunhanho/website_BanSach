using System;
using System.Runtime.Caching;
using System.Threading;
using System.Threading.Tasks;
using webstie_BanSach.Infrastructure;

namespace webstie_BanSach.Security
{
    public sealed class PasswordResetSession
    {
        public string Token, Email, DeliveryEmail, FullName, PasswordFingerprint;
        public long? UserId;
        public int RoleId, WrongCode, TotalChecks;
        public byte[] Mac;
        public DateTime ExpiresUtc, CodeExpiresUtc, ResendUtc, ResetUntilUtc;
        public bool Verified, Deliverable;
        public readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
    }
    public static class PasswordResetOtp
    {
        private static readonly MemoryCache Pending = new MemoryCache("PasswordResetSessions");
        private static readonly object Sync = new object();
        public static string Fingerprint(string password) { return RegistrationOtp.Key("password-reset-snapshot\n" + (password ?? "")); }
        public static PasswordResetSession Create(string email, string deliveryEmail, string name, long? userId, int roleId, string fingerprint)
        {
            lock (Sync) {
                if (Pending.GetCount() >= 1000) return null;
                var p = new PasswordResetSession { Token = RegistrationOtp.Token(), Email = email, DeliveryEmail = deliveryEmail, FullName = name, UserId = userId, RoleId = roleId, PasswordFingerprint = fingerprint, ExpiresUtc = DateTime.UtcNow.AddMinutes(30) };
                Pending.Set(p.Token, p, new DateTimeOffset(p.ExpiresUtc)); return p;
            }
        }
        public static PasswordResetSession Get(string token) { if (string.IsNullOrEmpty(token) || token.Length != 43) return null; var p = Pending.Get(token) as PasswordResetSession; return p != null && p.ExpiresUtc > DateTime.UtcNow ? p : null; }
        public static void Remove(PasswordResetSession p) { if (p != null) Pending.Remove(p.Token); }
        public static async Task RemoveAsync(PasswordResetSession p)
        {
            if (p == null) return;
            await p.Gate.WaitAsync();
            try { Remove(p); }
            finally { p.Gate.Release(); }
        }

        public static async Task<string> VerifyAsync(PasswordResetSession p, string code, string ip)
        {
            await p.Gate.WaitAsync();
            try { return CheckLocked(p, code, ip); }
            finally { p.Gate.Release(); }
        }

        public static async Task<string> SendAsync(PasswordResetSession p, string ip)
        {
            await p.Gate.WaitAsync();
            try {
                var now = DateTime.UtcNow;
                if (Get(p.Token) != p || p.Verified) return "expired";
                if (p.ResendUtc > now) return "wait";
                if (!RegistrationOtp.Consume("password-reset-send", p.Email, ip, 5)) return "limit";
                var code = RegistrationOtp.Code(); var mac = RegistrationOtp.Mac("password-reset", p.Token, code);
                bool delivered = false;
                if (p.UserId.HasValue) {
                    try { await EmailService.SendResetCodeAsync(p.DeliveryEmail, p.FullName, code); delivered = true; }
                    catch (Exception) { System.Diagnostics.Trace.TraceWarning("Password reset mail delivery failed."); }
                }
                if (Get(p.Token) != p) return "expired";
                p.ResendUtc = DateTime.UtcNow.AddSeconds(60);
                if (delivered || !p.UserId.HasValue || p.Mac == null) {
                    p.Mac = mac; p.Deliverable = delivered; var codeExpiry = DateTime.UtcNow.AddMinutes(5); p.CodeExpiresUtc = codeExpiry < p.ExpiresUtc ? codeExpiry : p.ExpiresUtc; p.WrongCode = 0;
                }
                return null;
            } finally { p.Gate.Release(); }
        }
        public static string CheckLocked(PasswordResetSession p, string code, string ip)
        {
            if (Get(p.Token) != p) return "Phiên khôi phục đã hết hạn. Vui lòng bắt đầu lại.";
            if (p.Verified) return "Mã đã được sử dụng.";
            if (p.TotalChecks >= 20 || !RegistrationOtp.Consume("password-reset-verify", p.Email, ip, 20)) return "Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.";
            p.TotalChecks++;
            if (p.Mac == null || p.WrongCode >= 5) return "Mã đã bị vô hiệu hóa. Vui lòng gửi lại mã.";
            if (p.CodeExpiresUtc <= DateTime.UtcNow) return "Mã đã hết hạn. Vui lòng gửi lại mã.";
            var validFormat = code != null && System.Text.RegularExpressions.Regex.IsMatch(code, "^[0-9]{6}$");
            var actual = RegistrationOtp.Mac("password-reset", p.Token, validFormat ? code : string.Empty); var diff = 0;
            for (var i = 0; i < actual.Length; i++) diff |= actual[i] ^ p.Mac[i];
            if (!validFormat || diff != 0 || !p.Deliverable || !p.UserId.HasValue) { p.WrongCode++; if (p.WrongCode >= 5) p.Mac = null; return p.WrongCode >= 5 ? "Mã đã bị vô hiệu hóa. Vui lòng gửi lại mã." : "Mã xác thực không chính xác."; }
            p.Mac = null; p.Verified = true; var grant = DateTime.UtcNow.AddMinutes(10); p.ResetUntilUtc = grant < p.ExpiresUtc ? grant : p.ExpiresUtc; return null;
        }
    }
}