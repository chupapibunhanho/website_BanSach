using System;
using System.Runtime.Caching;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using webstie_BanSach.Infrastructure;

namespace webstie_BanSach.Security
{
    public sealed class PendingRegistration
    {
        public string Token, Email, FullName, PasswordHash, Ip;
        public byte[] Mac;
        public DateTime ExpiresUtc, CodeExpiresUtc, ResendUtc;
        public int WrongCode, TotalChecks;
        public readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
    }
    public static class RegistrationOtp
    {
        private static readonly MemoryCache Pending = new MemoryCache("PendingRegistrations");
        private static readonly MemoryCache Limits = new MemoryCache("RegistrationOtpLimits");
        private static readonly object Sync = new object();
        private static readonly byte[] Secret = RandomBytes(32);
        private static byte[] RandomBytes(int length) { var b = new byte[length]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b); return b; }
        internal static string Token() { return Convert.ToBase64String(RandomBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_'); }
        internal static string Key(string input) { using (var h = new HMACSHA256(Secret)) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(input ?? ""))); }
        internal static byte[] Mac(string purpose, string token, string code) { using (var h = new HMACSHA256(Secret)) return h.ComputeHash(Encoding.UTF8.GetBytes(purpose + "\n" + token + "\n" + code)); }
        internal static string Code() { uint n; do { n = BitConverter.ToUInt32(RandomBytes(4), 0); } while (n >= 4294000000U); return (n % 1000000U).ToString("D6", System.Globalization.CultureInfo.InvariantCulture); }
        internal static bool Consume(string purpose, string email, string ip, int max)
        {
            lock (Sync) {
                var ek = purpose + ":e:" + Key(email); var ik = purpose + ":i:" + Key(ip);
                var e = (int?)(Limits.Get(ek)) ?? 0; var i = (int?)(Limits.Get(ik)) ?? 0;
                if (e >= max || i >= max) return false;
                var expiry = DateTimeOffset.UtcNow.AddMinutes(30);
                if (e == 0) Limits.Set(ek, 1, expiry); else Limits.Set(ek, e + 1, expiry);
                if (i == 0) Limits.Set(ik, 1, expiry); else Limits.Set(ik, i + 1, expiry);
                return true;
            }
        }
        public static PendingRegistration Create(string email, string name, string hash, string ip)
        {
            lock (Sync) {
                if (Pending.GetCount() >= 1000) return null;
                var p = new PendingRegistration { Token = Token(), Email = email, FullName = name, PasswordHash = hash, Ip = ip ?? "", ExpiresUtc = DateTime.UtcNow.AddMinutes(30) };
                Pending.Set(p.Token, p, new DateTimeOffset(p.ExpiresUtc)); return p;
            }
        }
        public static PendingRegistration Get(string token) { if (string.IsNullOrEmpty(token) || token.Length != 43) return null; var p = Pending.Get(token) as PendingRegistration; return p != null && p.ExpiresUtc > DateTime.UtcNow ? p : null; }
        public static void Remove(PendingRegistration p) { if (p != null) Pending.Remove(p.Token); }
        public static async Task<bool> TryRemoveForEditAsync(PendingRegistration p)
        {
            if (p == null) return false;
            await p.Gate.WaitAsync();
            try
            {
                if (Get(p.Token) != p) return false;
                Remove(p);
                return true;
            }
            finally { p.Gate.Release(); }
        }

        public static async Task<string> SendAsync(PendingRegistration p, string ip)
        {
            await p.Gate.WaitAsync();
            try {
                var now = DateTime.UtcNow;
                if (Get(p.Token) != p) return "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại.";
                if (p.ResendUtc > now) return "Vui lòng đợi trước khi gửi lại mã.";
                if (!Consume("send", p.Email, ip, 5)) return "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau.";
                var code = Code(); var mac = Mac("register", p.Token, code);
                try { await EmailService.SendRegistrationCodeAsync(p.Email, p.FullName, code); }
                catch (Exception ex) when (ex is System.Net.Mail.SmtpException || ex is InvalidOperationException || ex is TimeoutException || ex is System.Net.Sockets.SocketException || ex is FormatException || ex is ArgumentException) { return "Không thể gửi email xác thực lúc này. Vui lòng thử lại sau."; }
                if (Get(p.Token) != p) return "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại.";
                now = DateTime.UtcNow; p.Mac = mac; p.CodeExpiresUtc = now.AddMinutes(5); p.ResendUtc = now.AddSeconds(60); p.WrongCode = 0;
                return null;
            } finally { p.Gate.Release(); }
        }
        public static string CheckLocked(PendingRegistration p, string code, string ip)
        {
            var now = DateTime.UtcNow;
            if (Get(p.Token) != p) return "Phiên đăng ký đã hết hạn. Vui lòng đăng ký lại.";
            if (p.TotalChecks >= 20 || !Consume("verify", p.Email, ip, 20)) return "Bạn đã thử quá nhiều lần. Vui lòng đăng ký lại sau.";
            p.TotalChecks++;
            if (p.Mac == null || p.WrongCode >= 5) return "Mã đã bị vô hiệu hóa. Vui lòng gửi lại mã.";
            if (p.CodeExpiresUtc <= now) return "Mã đã hết hạn. Vui lòng gửi lại mã.";
            if (code == null || code.Length != 6 || !System.Text.RegularExpressions.Regex.IsMatch(code, "^[0-9]{6}$")) { p.WrongCode++; if (p.WrongCode >= 5) { p.Mac = null; return "Mã đã bị vô hiệu hóa. Vui lòng gửi lại mã."; } return "Mã xác thực không chính xác."; }
            var actual = Mac("register", p.Token, code); var diff = 0; for (var j = 0; j < actual.Length; j++) diff |= actual[j] ^ p.Mac[j];
            if (diff != 0) { p.WrongCode++; if (p.WrongCode >= 5) p.Mac = null; return p.WrongCode >= 5 ? "Mã đã bị vô hiệu hóa. Vui lòng gửi lại mã." : "Mã xác thực không chính xác."; }
            return null;
        }
        public static string Mask(string email) { var at = email.IndexOf('@'); return at <= 0 ? "***" : email.Substring(0,1) + "***" + email.Substring(at); }
    }
}