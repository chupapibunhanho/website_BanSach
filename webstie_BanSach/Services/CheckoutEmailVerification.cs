using System;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;

namespace webstie_BanSach.Services
{
    // One instance belongs to one server-side checkout session and is never a global identity.
    public sealed class CheckoutEmailVerification
    {
        private readonly string token;
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private byte[] mac;
        private string pendingEmail;
        private DateTime expiresUtc;
        private DateTime resendUtc;
        private int failures;
        private int checks;
        public string VerifiedEmail { get; private set; }
        public bool HasPendingCode { get { return mac != null && expiresUtc > DateTime.UtcNow; } }

        public CheckoutEmailVerification(string checkoutToken)
        {
            if (string.IsNullOrEmpty(checkoutToken)) throw new ArgumentException("A checkout token is required.", "checkoutToken");
            token = checkoutToken;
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
                if (resendUtc > now) return "Vui lòng đợi trước khi gửi lại mã.";
                if (!RegistrationOtp.Consume("checkout:send", email, ip, 5))
                    return "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau.";
                var code = RegistrationOtp.Code();
                var newMac = RegistrationOtp.Mac("checkout", token + "\n" + email, code);
                try { await EmailService.SendCheckoutCodeAsync(email, name ?? "", code); }
                catch (Exception ex) when (ex is SmtpException || ex is InvalidOperationException ||
                    ex is TimeoutException || ex is System.Net.Sockets.SocketException || ex is FormatException || ex is ArgumentException)
                { return "Không thể gửi email xác thực lúc này. Vui lòng thử lại sau."; }
                pendingEmail = email; mac = newMac; VerifiedEmail = null;
                expiresUtc = DateTime.UtcNow.AddMinutes(5); resendUtc = DateTime.UtcNow.AddSeconds(60);
                failures = 0; checks = 0;
                return null;
            }
            finally { gate.Release(); }
        }

        public async Task<string> VerifyAsync(string email, string code, string ip)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            await gate.WaitAsync();
            try
            {
                if (checks >= 20 || !RegistrationOtp.Consume("checkout:verify", email, ip, 20))
                    return "Bạn đã thử quá nhiều lần. Vui lòng thử lại sau.";
                checks++;
                if (!string.Equals(email, pendingEmail, StringComparison.Ordinal) || mac == null ||
                    failures >= 5 || expiresUtc <= DateTime.UtcNow)
                    return "Mã không còn hiệu lực. Vui lòng gửi lại mã.";
                var validFormat = code != null && code.Length == 6 && System.Text.RegularExpressions.Regex.IsMatch(code, "^[0-9]{6}$");
                var candidate = RegistrationOtp.Mac("checkout", token + "\n" + email, validFormat ? code : "");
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
        public async Task InvalidateAsync()
        {
            await gate.WaitAsync();
            try { VerifiedEmail = null; mac = null; pendingEmail = null; failures = 0; }
            finally { gate.Release(); }
        }
    }
}
