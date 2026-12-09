using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web;

namespace webstie_BanSach.Services
{
    public static class EmailService
    {
        public static async Task SendRegistrationCodeAsync(string address, string name, string code)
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
                message.From = new MailAddress(from, senderName); message.To.Add(address); message.Subject = "Xác thực đăng ký tài khoản - Nhà Sách Online"; message.IsBodyHtml = true;
                message.Body = "<div style='font-family:Arial,sans-serif;max-width:560px;margin:auto;padding:24px;color:#1e293b'><h2 style='color:#4f46e5'>Nhà Sách Online</h2><h3>Xác thực đăng ký tài khoản</h3><p>Xin chào " + HttpUtility.HtmlEncode(name) + ",</p><p>Mã xác thực của bạn là:</p><p style='font-size:32px;letter-spacing:8px;font-weight:bold;color:#4f46e5'>" + HttpUtility.HtmlEncode(code) + "</p><p>Mã có hiệu lực trong 5 phút. Không chia sẻ mã với bất kỳ ai.</p><p>Nếu bạn không yêu cầu đăng ký, hãy bỏ qua email này.</p><hr><small>Nhà Sách Online</small></div>";
                client.EnableSsl = true; client.UseDefaultCredentials = false; client.Credentials = new NetworkCredential(user, password); client.Timeout = 15000;
                var sending = client.SendMailAsync(message);
                if (await Task.WhenAny(sending, Task.Delay(15000)) != sending) throw new TimeoutException();
                await sending;
            }
        }
    }
}