using System.Net;
using System.Net.Mail;

namespace QuanLyChiTieu.Services
{
    // Gửi email của ứng dụng (dùng cho chức năng quên mật khẩu)
    public interface IAppEmailSender
    {
        // false nếu chưa cấu hình mục "Email" trong appsettings.json
        bool IsConfigured { get; }
        Task SendAsync(string to, string subject, string htmlBody);
    }

    // Gửi qua SMTP (ví dụ Gmail). Cấu hình trong appsettings.json:
    // "Email": { "Host": "smtp.gmail.com", "Port": 587, "EnableSsl": true,
    //            "User": "...", "Password": "...", "From": "...", "FromName": "..." }
    public class SmtpEmailSender : IAppEmailSender
    {
        private readonly IConfiguration _config;

        public SmtpEmailSender(IConfiguration config)
        {
            _config = config;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_config["Email:Host"]) &&
            !string.IsNullOrWhiteSpace(_config["Email:From"]);

        public async Task SendAsync(string to, string subject, string htmlBody)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Chưa cấu hình mục Email trong appsettings.json.");

            var host = _config["Email:Host"]!;
            var port = int.TryParse(_config["Email:Port"], out var p) ? p : 587;
            var enableSsl = !bool.TryParse(_config["Email:EnableSsl"], out var ssl) || ssl;
            var user = _config["Email:User"];
            var password = _config["Email:Password"];
            var from = _config["Email:From"]!;
            var fromName = _config["Email:FromName"] ?? "Quản lý chi tiêu";

            using var message = new MailMessage
            {
                From = new MailAddress(from, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true,
                SubjectEncoding = System.Text.Encoding.UTF8,
                BodyEncoding = System.Text.Encoding.UTF8
            };
            message.To.Add(new MailAddress(to));

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Timeout = 15000
            };
            if (!string.IsNullOrWhiteSpace(user))
                client.Credentials = new NetworkCredential(user, password);

            await client.SendMailAsync(message);
        }
    }
}
