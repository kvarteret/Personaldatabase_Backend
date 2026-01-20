using System.Threading.Tasks;
using KvarteretBackend.Application.Services.Messaging;

namespace KvarteretBackend.Application.Services.Messaging
{
    public interface IEmailSender
    {
        Task SendEmailAsync(string email, string subject, string message);
    }
}