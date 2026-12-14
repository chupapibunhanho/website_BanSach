using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace webstie_BanSach.Infrastructure
{
    public sealed class OrderEmailLine
    {
        public string Title { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
    public sealed class OrderEmailDetails
    {
        public string OrderCode { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string BuyerName { get; set; }
        public string BuyerEmail { get; set; }
        public string PaymentMethod { get; set; }
        public string OrderStatus { get; set; }
        public string PaymentStatus { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public string VoucherCode { get; set; }
        public decimal ShippingFee { get; set; }
        public IList<OrderEmailLine> Lines { get; set; }
    }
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
        public static Task SendCheckoutCodeAsync(string address, string name, string code)
        {
            var plain = "Mã xác thực email khi đặt hàng: " + code + ". Mã có hiệu lực 5 phút. Không chia sẻ mã.";
            var body = "<p>Mã xác thực email khi đặt hàng:</p><p style='font-size:32px;letter-spacing:8px;font-weight:bold;color:#4f46e5'>" +
                HttpUtility.HtmlEncode(code) + "</p><p>Mã có hiệu lực trong 5 phút. Không chia sẻ mã. Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>";
            return SendAsync(address, "Xác thực email đặt hàng - Nhà Sách Online", plain, Html("Xác thực email đặt hàng", name, body));
        }
        public static Task SendPasswordChangedAsync(string address, string name, DateTime changedUtc)
        {
            var time = changedUtc.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
            var plain = "Mật khẩu tài khoản của bạn đã được thay đổi lúc " + time + ". Nếu bạn không thực hiện, hãy bảo vệ tài khoản và liên hệ bộ phận hỗ trợ của website.";
            return SendAsync(address, "Mật khẩu tài khoản của bạn đã được thay đổi", plain, Html("Mật khẩu tài khoản đã được thay đổi", name, "<p>Mật khẩu đã được cập nhật lúc " + HttpUtility.HtmlEncode(time) + ".</p><p>Nếu bạn không thực hiện, hãy bảo vệ tài khoản và liên hệ bộ phận hỗ trợ của website.</p>"));
        }
        public static Task SendChangePasswordNoticeAsync(string address, string name, DateTime changedUtc)
        {
            var time = DateTime.SpecifyKind(changedUtc, DateTimeKind.Utc).AddHours(7).ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.GetCultureInfo("vi-VN")) + " (giờ Việt Nam)";
            var notice = "Mật khẩu tài khoản của bạn đã được thay đổi lúc " + time + ". Nếu bạn không thực hiện, hãy dùng chức năng Quên mật khẩu để bảo vệ và khôi phục tài khoản.";
            return SendAsync(address, "Mật khẩu tài khoản Nhà Sách Online của bạn đã được thay đổi", "Xin chào " + name + ", " + notice,
                Html("Mật khẩu tài khoản đã được thay đổi", name, "<p>" + HttpUtility.HtmlEncode(notice) + "</p>"));
        }
        public static Task SendOrderConfirmationAsync(OrderEmailDetails order)
        {
            if (order == null || order.Lines == null || order.Lines.Count == 0)
                throw new ArgumentException("Order details are required.", "order");
            var culture = CultureInfo.GetCultureInfo("vi-VN");
            Func<decimal, string> money = value => value.ToString("#,##0.##", culture) + " ₫";
            var plain = new StringBuilder();
            var html = new StringBuilder();
            plain.AppendLine("Mã đơn hàng: " + order.OrderCode);
            plain.AppendLine("Thời gian đặt: " + order.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC");
            html.Append("<p>Mã đơn hàng: <strong>").Append(HttpUtility.HtmlEncode(order.OrderCode))
                .Append("</strong><br>Thời gian đặt: ").Append(HttpUtility.HtmlEncode(order.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC"))
                .Append("</p><table style='width:100%;border-collapse:collapse'><tr><th align='left'>Sản phẩm</th><th align='right'>Số lượng</th><th align='right'>Đơn giá</th></tr>");
            foreach (var line in order.Lines)
            {
                plain.AppendLine(line.Title + " × " + line.Quantity + " — " + money(line.UnitPrice));
                html.Append("<tr><td style='padding:8px;border-bottom:1px solid #eee'>").Append(HttpUtility.HtmlEncode(line.Title))
                    .Append("</td><td align='right'>").Append(line.Quantity.ToString(CultureInfo.InvariantCulture))
                    .Append("</td><td align='right'>").Append(HttpUtility.HtmlEncode(money(line.UnitPrice))).Append("</td></tr>");
            }
            html.Append("</table>");
            var summary = "Tạm tính: " + money(order.Subtotal) + (string.IsNullOrEmpty(order.VoucherCode)?"":"\nMã giảm giá: " + order.VoucherCode) + "\nGiảm giá: " + money(order.Discount) +
                "\nVận chuyển: " + money(order.ShippingFee) + "\nTổng tiền: " + money(order.Subtotal - order.Discount + order.ShippingFee) +
                "\nPhương thức: " + order.PaymentMethod + "\nTrạng thái đơn: " + order.OrderStatus + "\nTrạng thái thanh toán: " + order.PaymentStatus;
            plain.AppendLine(summary);
            html.Append("<p style='white-space:pre-line'>").Append(HttpUtility.HtmlEncode(summary)).Append("</p>");
            return SendAsync(order.BuyerEmail, "Xác nhận đơn hàng - Nhà Sách Online", plain.ToString(), Html("Xác nhận đơn hàng", order.BuyerName, html.ToString()));
        }
        public static Task SendOrderCancellationAsync(OrderEmailDetails order) {
            if(order==null || order.Lines==null || order.Lines.Count==0) throw new ArgumentException("Order details are required.");
            var vi=CultureInfo.GetCultureInfo("vi-VN"); var plain=new StringBuilder();
            plain.AppendLine("Đơn hàng "+order.OrderCode+" đã được hủy.");
            foreach(var line in order.Lines) plain.AppendLine(line.Title+" × "+line.Quantity+" — "+line.UnitPrice.ToString("#,##0.##",vi)+" ₫");
            plain.AppendLine("Tổng đơn: "+(order.Subtotal-order.Discount+order.ShippingFee).ToString("#,##0.##",vi)+" ₫");
            plain.AppendLine("Phương thức: "+order.PaymentMethod+" · "+order.PaymentStatus);
            plain.AppendLine("Voucher đã sử dụng không được hoàn lại khi hủy đơn.");
            var text=plain.ToString();
            return SendAsync(order.BuyerEmail,"Đơn hàng của bạn đã được hủy – Nhà Sách Online",text,Html("Đơn hàng đã được hủy",order.BuyerName,"<p style='white-space:pre-line'>"+HttpUtility.HtmlEncode(text)+"</p>"));
        }
    }
}
