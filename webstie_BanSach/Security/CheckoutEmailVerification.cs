using webstie_BanSach.Infrastructure;
using System;
using System.Net.Mail;
using System.Runtime.Caching;
using System.Threading;
using System.Threading.Tasks;

namespace webstie_BanSach.Security
{
    // One instance belongs to one server-side checkout session and is never a global identity.
    public sealed class CheckoutEmailVerification
    {
        private readonly string token;
        private readonly Func<string, string, string, Task> sender;
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private byte[] mac;
        private string pendingEmail;
        private string issue;
        private DateTime expiresUtc;
        private int failures;
        private int checks;
        private int sends;
        private const int MaxSessionSends = 5;
        private static readonly MemoryCache EmailCooldowns = new MemoryCache("CheckoutEmailCooldowns");
        private static readonly object CooldownLock = new object();
        private sealed class Cooldown { public DateTime UntilUtc; }
        public string VerifiedEmail { get; private set; }
        public bool HasPendingCode { get { return mac != null && expiresUtc > DateTime.UtcNow; } }
        public string IssueFor(string email) {
            email = (email ?? "").Trim().ToLowerInvariant();
            return email == pendingEmail || email == VerifiedEmail ? issue : null;
        }

        public CheckoutEmailVerification(string checkoutToken) : this(checkoutToken, EmailService.SendCheckoutCodeAsync) { }
        internal CheckoutEmailVerification(string checkoutToken, Func<string, string, string, Task> sendCode)
        {
            if (string.IsNullOrEmpty(checkoutToken)) throw new ArgumentException("A checkout token is required.", "checkoutToken");
            if (sendCode == null) throw new ArgumentNullException("sendCode");
            token = checkoutToken;
            sender = sendCode;
        }

        public async Task<string> SendAsync(string email, string name, string ip)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            try { if (new MailAddress(email).Address != email || email.Length > 255) return "Email không hợp lệ."; }
            catch (FormatException) { return "Email không hợp lệ."; }
            catch (ArgumentException) { return "Email không hợp lệ."; }
            await gate.WaitAsync();
            try
            {
                var now = DateTime.UtcNow;
                if (!string.Equals(email, pendingEmail, StringComparison.Ordinal)) {
                    VerifiedEmail = null; mac = null; pendingEmail = null; issue = null; failures = 0;
                }
                if (sends >= MaxSessionSends) return "Bạn đã vượt giới hạn gửi mã trong phiên thanh toán.";
                var cooldownKey = RegistrationOtp.Key("checkout-cooldown\n" + email);
                Cooldown reservation;
                lock (CooldownLock) {
                    var current = EmailCooldowns.Get(cooldownKey) as Cooldown;
                    if (current != null && current.UntilUtc > now) return "Vui lòng đợi trước khi gửi lại mã.";
                    reservation = new Cooldown { UntilUtc = now.AddSeconds(60) };
                    EmailCooldowns.Set(cooldownKey, reservation, new DateTimeOffset(reservation.UntilUtc));
                }
                if (!RegistrationOtp.Consume("checkout:send", email, ip, 5))
                {
                    lock (CooldownLock) { if (ReferenceEquals(EmailCooldowns.Get(cooldownKey), reservation)) EmailCooldowns.Remove(cooldownKey); }
                    return "Bạn đã vượt giới hạn gửi mã. Vui lòng thử lại sau.";
                }
                sends++;
                var code = RegistrationOtp.Code();
                var newIssue = RegistrationOtp.Token();
                var newMac = RegistrationOtp.Mac("checkout", token + "\n" + email + "\n" + newIssue, code);
                try { await sender(email, name ?? "", code); }
                catch (Exception ex) when (ex is SmtpException || ex is InvalidOperationException ||
                    ex is TimeoutException || ex is System.Net.Sockets.SocketException || ex is FormatException || ex is ArgumentException)
                {
                    lock (CooldownLock) { if (ReferenceEquals(EmailCooldowns.Get(cooldownKey), reservation)) EmailCooldowns.Remove(cooldownKey); }
                    return "Không thể gửi email xác thực lúc này. Vui lòng thử lại sau.";
                }
                pendingEmail = email; issue = newIssue; mac = newMac; VerifiedEmail = null;
                expiresUtc = DateTime.UtcNow.AddMinutes(5);
                lock (CooldownLock) {
                    reservation.UntilUtc = DateTime.UtcNow.AddSeconds(60);
                    EmailCooldowns.Set(cooldownKey, reservation, new DateTimeOffset(reservation.UntilUtc));
                }
                failures = 0; checks = 0;
                return null;
            }
            finally { gate.Release(); }
        }

        public async Task<string> VerifyAsync(string email, string code, string expectedIssue, string ip)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            await gate.WaitAsync();
            try
            {
                if (checks >= 20 || !RegistrationOtp.Consume("checkout:verify", email, ip, 20))
                    return "Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.";
                checks++;
                if (!string.Equals(email, pendingEmail, StringComparison.Ordinal) || !string.Equals(issue, expectedIssue, StringComparison.Ordinal) || mac == null || failures >= 5)
                    return "Mã không còn hiệu lực. Vui lòng gửi lại mã.";
                if (expiresUtc <= DateTime.UtcNow) return "Mã xác thực đã hết hạn.";
                var validFormat = code != null && code.Length == 6 && System.Text.RegularExpressions.Regex.IsMatch(code, "^[0-9]{6}$");
                var candidate = RegistrationOtp.Mac("checkout", token + "\n" + email + "\n" + issue, validFormat ? code : "");
                int difference = 0;
                for (int i = 0; i < candidate.Length; i++) difference |= candidate[i] ^ mac[i];
                if (!validFormat || difference != 0)
                {
                    failures++;
                    if (failures >= 5) mac = null;
                    return failures >= 5 ? "Mã đã bị vô hiệu hóa. Vui lòng gửi lại mã." : "Mã xác thực không chính xác.";
                }
                VerifiedEmail = email; mac = null;
                return null;
            }
            finally { gate.Release(); }
        }
        public async Task InvalidateAsync(string email, string expectedIssue)
        {
            await gate.WaitAsync();
            try {
                email = (email ?? "").Trim().ToLowerInvariant();
                if ((email == pendingEmail || email == VerifiedEmail) && !string.IsNullOrEmpty(expectedIssue) &&
                    string.Equals(issue, expectedIssue, StringComparison.Ordinal)) {
                    VerifiedEmail = null; mac = null; pendingEmail = null; issue = null; failures = 0;
                }
            }
            finally { gate.Release(); }
        }
        public async Task SelectEmailAsync(string email)
        {
            await gate.WaitAsync();
            try {
                if (!string.Equals(email, pendingEmail, StringComparison.Ordinal)) {
                    VerifiedEmail = null; mac = null; pendingEmail = null; issue = null; failures = 0;
                }
            } finally { gate.Release(); }
        }
        public async Task<CheckoutOtpStatus> StatusAsync(string email)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            await gate.WaitAsync();
            try {
                Cooldown cooldown;
                lock (CooldownLock) cooldown = EmailCooldowns.Get(RegistrationOtp.Key("checkout-cooldown\n" + email)) as Cooldown;
                return new CheckoutOtpStatus {
                    ServerUtc = DateTime.UtcNow,
                    ResendUtc = cooldown == null ? DateTime.MinValue : cooldown.UntilUtc,
                    CodeExpiresUtc = email == pendingEmail && mac != null ? expiresUtc : DateTime.MinValue,
                    Pending = email == pendingEmail && mac != null && expiresUtc > DateTime.UtcNow,
                    Verified = email == VerifiedEmail,
                    Issue = email == pendingEmail || email == VerifiedEmail ? issue : null,
                    LimitReached = sends >= MaxSessionSends
                };
            } finally { gate.Release(); }
        }
    }
    public sealed class CheckoutOtpStatus
    {
        public DateTime ServerUtc, ResendUtc, CodeExpiresUtc;
        public bool Pending, Verified, LimitReached;
        public string Issue;
    }
}
