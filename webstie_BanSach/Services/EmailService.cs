using System;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace webstie_BanSach.Services
{
    public static class EmailService
    {
        private static async Task SendAsync(string address, string subject, string text, string html)
        {
            var host = Environment.GetEnvironmentVariable("BOOKSTORE_SMTP_HOST");
            var user = Environment.GetEnvironmentVariable("BOOKSTORE_SMTP_USERNAME");
            var password = Environment.GetEnvironmentVariable("BOOKSTORE_SMTP_PASSWORD");
            var from = Environment.GetEnvironmentVariable("BOOKSTORE_SMTP_FROM");
            var senderName = Environment.GetEnvironmentVariable("BOOKSTORE_SMTP_NAME") ?? "Nhà Sách Online";
            int port;
            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(from) || !int.TryParse(Environment.GetEnvironmentVariable("BOOKSTORE_SMTP_PORT"), out port) || port < 1 || port > 65535) throw new InvalidOperationException("SMTP is not configured.");
            using (var message = new MailMessage())
            using (var client = new SmtpClient(host, port)) {
                message.From = new MailAddress(from, senderName); message.To.Add(address); message.Subject = subject; message.SubjectEncoding = Encoding.UTF8;
                message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(text, Encoding.UTF8, "text/plain"));
                message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, Encoding.UTF8, "text/html"));
                client.EnableSsl = true; client.UseDefaultCredentials = false; client.Credentials = new NetworkCredential(user, password); client.Timeout = 15000;
                var sending = client.SendMailAsync(message);
                if (await Task.WhenAny(sending, Task.Delay(15000)) != sending) throw new TimeoutException();
                await sending;
            }
        }
        private static string Html(string heading, string name, string body)
        {
            return "<div style='font-family:Arial,sans-serif;max-width:560px;margin:auto;padding:24px;color:#1e293b'><h2 style='color:#4f46e5'>Nhà Sách Online</h2><h3>" + HttpUtility.HtmlEncode(heading) + "</h3><p>Xin chào " + HttpUtility.HtmlEncode(name) + ",</p>" + body + "<hr><small>Nhà Sách Online</small></div>";
        }
        public static Task SendRegistrationCodeAsync(string address, string name, string code)
        {
            var plain = "Xin chào " + name + ", mã xác thực đăng ký: " + code + ". Mã có hiệu lực 5 phút. Không chia sẻ mã. Nếu bạn không yêu cầu, hãy bỏ qua email.";
            var body = "<p>Mã xác thực của bạn là:</p><p style='font-size:32px;letter-spacing:8px;font-weight:bold;color:#4f46e5'>" + HttpUtility.HtmlEncode(code) + "</p><p>Mã có hiệu lực trong 5 phút. Không chia sẻ mã với bất kỳ ai.</p><p>Nếu bạn không yêu cầu đăng ký, hãy bỏ qua email này.</p>";
            return SendAsync(address, "Xác thực đăng ký tài khoản - Nhà Sách Online", plain, Html("Xác thực đăng ký tài khoản", name, body));
        }
        public static Task SendResetCodeAsync(string address, string name, string code)
        {
            var plain = "Xin chào " + name + ", mã xác thực đặt lại mật khẩu: " + code + ". Mã có hiệu lực 5 phút. Không chia sẻ mã. Nếu bạn không yêu cầu, hãy bỏ qua email.";
            var body = "<p>Mã xác thực đặt lại mật khẩu:</p><p style='font-size:32px;letter-spacing:8px;font-weight:bold;color:#4f46e5'>" + HttpUtility.HtmlEncode(code) + "</p><p>Mã có hiệu lực trong 5 phút. Không chia sẻ mã với bất kỳ ai.</p><p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>";
            return SendAsync(address, "Mã xác thực đặt lại mật khẩu - Nhà Sách Online", plain, Html("Mã xác thực đặt lại mật khẩu", name, body));
        }
        public static Task SendPasswordChangedAsync(string address, string name, DateTime changedUtc)
        {
            var time = changedUtc.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
            var plain = "Mật khẩu tài khoản của bạn đã được thay đổi lúc " + time + ". Nếu bạn không thực hiện, hãy bảo vệ tài khoản và liên hệ bộ phận hỗ trợ của website.";
            return SendAsync(address, "Mật khẩu tài khoản của bạn đã được thay đổi", plain, Html("Mật khẩu tài khoản đã được thay đổi", name, "<p>Mật khẩu đã được cập nhật lúc " + HttpUtility.HtmlEncode(time) + ".</p><p>Nếu bạn không thực hiện, hãy bảo vệ tài khoản và liên hệ bộ phận hỗ trợ của website.</p>"));
        }
    }
}