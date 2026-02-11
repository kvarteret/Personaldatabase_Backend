using System.Threading.Tasks;

namespace KvarteretBackend.ExternalServices.Email;

public interface IEmailSender
{
    Task SendEmailAsync(string email, string subject, string message);
}
