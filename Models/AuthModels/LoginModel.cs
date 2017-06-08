using System.Security.Cryptography;
using System.Text;

namespace KvarteretBackend.Models
{
    public class LoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }

        private byte[] GetHash(string inputString)
        {
            HashAlgorithm algorithm = SHA1.Create();  //or use SHA256.Create();
            return algorithm.ComputeHash(Encoding.UTF8.GetBytes(inputString));
        }

        public string PasswordAsSha1()
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte b in GetHash(this.Password))
                sb.Append(b.ToString("X2"));

            return sb.ToString().ToLower();
        }
    }
}