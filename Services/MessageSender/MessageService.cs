using System;
using System.Net;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;
using KvarteretBackend.Models;
using Microsoft.Extensions.Options;

namespace KvarteretBackend.Services
{
    public class MessageSender : IEmailSender, ISmsSender
    {
        private readonly Email _keys;

        public MessageSender(IOptions<Email> options) 
        {
            this._keys = options.Value;
        }   

        public Task SendEmailAsync(string email, string subject, string message)
        {
            var mail = new MimeMessage();
            mail.From.Add(new MailboxAddress(_keys.EmailAddress, _keys.EmailAddress));
            mail.To.Add(new MailboxAddress(email, email));
            mail.Subject = subject;

            mail.Body = new TextPart("plain")
            {
                Text = message
            };

            using (var client = new SmtpClient())
            {
                // For demo-purposes, accept all SSL certificates (in case the server supports STARTTLS)
                client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                client.Connect(_keys.EmailSmtp, 587, false);

                // Note: since we don't have an OAuth2 token, disable
                // the XOAUTH2 authentication mechanism.
                client.AuthenticationMechanisms.Remove("XOAUTH2");

                // Note: only needed if the SMTP server requires authentication
                if (_keys.RequiresAuth) {
                    client.Authenticate(_keys.EmailAddress, _keys.EmailPassword);
                }

                client.Send(mail);
                client.Disconnect(true);
            }

            return Task.FromResult(0);
        }

        public Task SendSmsAsync(string number, string message)
        {
            // TODO Plug in your SMS service here to send a text message.
            return Task.FromResult(0);
        }
    }
}