using System.Security.Cryptography;
using System.Text;
using KvarteretBackend.Utils;

namespace KvarteretBackend.Models
{
    public class LoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }

        public LoginModel(string Username, string Password) 
        {
            this.Username = Username;
            this.Password = Password;
        }

        public string PasswordAsSha1() {
            return PasswordHashUtil.PasswordAsSha1(this.Password);
        }
    }
}