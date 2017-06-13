using System.Threading.Tasks;

namespace KvarteretBackend.Services
{
    public interface ISmsSender
    {
        Task SendSmsAsync(string number, string message);
    }
}