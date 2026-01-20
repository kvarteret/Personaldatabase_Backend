using System.Threading.Tasks;
using KvarteretBackend.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;
using KvarteretBackend.Application.Services.Messaging;

namespace KvarteretBackend.Application.Services.Messaging
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpEmailSettings _options;

        public SmtpEmailSender(IOptions<SmtpEmailSettings> options)
        {
            _options = options.Value;
        }

        public async Task SendEmailAsync(string email, string subject, string message)
        {
            var mail = new MimeMessage();
            mail.From.Add(new MailboxAddress(_options.SenderName, _options.SenderEmail));
            mail.To.Add(new MailboxAddress(email, email));
            mail.Subject = subject;

            mail.Body = new TextPart(TextFormat.Html)
            {
                Text = message,
            };

            using var client = new SmtpClient();
            await client.ConnectAsync(_options.Server, 587, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_options.Account, _options.Password);

            await client.SendAsync(mail);
            await client.DisconnectAsync(quit: true);
        }
    }
}