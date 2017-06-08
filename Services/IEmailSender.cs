using System.Threading.Tasks;

namespace KvarteretBackend.Services
{
    public interface IEmailSender
    {
        Task SendEmailAsync(string email, string subject, string message);
    }
}