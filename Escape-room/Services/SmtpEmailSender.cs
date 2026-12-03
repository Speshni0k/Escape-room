using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace Escape_room.Services
{
    // Sends Identity's emails (confirm account, reset password) through any SMTP server,
    // e.g. Brevo, Mailgun or Gmail with an app password. Settings come from secrets.json or environment:
    // "Smtp": { "Host": "...", "Port": 587, "User": "...", "Password": "...", "From": "no-reply@your-site" }
    public class SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger) : IEmailSender
    {
        public static bool IsConfigured(IConfiguration config) => !string.IsNullOrWhiteSpace(config["Smtp:Host"]);

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var s = config.GetSection("Smtp");
            using var message = new MailMessage(s["From"] ?? s["User"]!, email, subject, htmlMessage) { IsBodyHtml = true };
            using var client = new SmtpClient(s["Host"], s.GetValue("Port", 587))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(s["User"], s["Password"]),
            };
            try
            {
                await client.SendMailAsync(message);
            }
            catch (SmtpException e)
            {
                // Don't show mail server details to the visitor; the page says the email was sent either way.
                logger.LogError(e, "Could not send \"{Subject}\" email.", subject);
            }
        }
    }
}
