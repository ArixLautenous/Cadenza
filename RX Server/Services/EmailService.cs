using System.Net;
using System.Net.Mail;

namespace RX_Server.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            var host = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SMTP_HOST"),
                _config["EmailSettings:SmtpHost"],
                "smtp.gmail.com");

            var portRaw = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SMTP_PORT"),
                _config["EmailSettings:SmtpPort"],
                "587");
            var port = int.TryParse(portRaw, out var parsedPort) ? parsedPort : 587;

            var email = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SMTP_USER"),
                _config["EmailSettings:SmtpUser"]);
            var pass = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SMTP_PASS"),
                _config["EmailSettings:SmtpPass"]);

            if (string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(pass)
                || email.Contains("your_", StringComparison.OrdinalIgnoreCase)
                || pass.Contains("your_", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Chưa cấu hình thông tin SMTP (SMTP_USER / SMTP_PASS) trong file .env.");
            }

            using (var client = new SmtpClient(host, port))
            {
                client.EnableSsl = true;
                client.Credentials = new NetworkCredential(email, pass);
                
                var mailMessage = new MailMessage
                {
                    From = new MailAddress(email),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(to);

                await client.SendMailAsync(mailMessage);
            }
        }

        private static string FirstNonEmpty(params string?[] candidates)
        {
            foreach (var c in candidates)
            {
                if (!string.IsNullOrWhiteSpace(c))
                    return c.Trim();
            }
            return string.Empty;
        }
    }
}
