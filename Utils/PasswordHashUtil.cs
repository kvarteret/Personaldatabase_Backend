using System.Security.Cryptography;
using System.Text;

namespace KvarteretBackend.Utils
{
    public class PasswordHashUtil
    {
        private static byte[] GetHash(string inputString)
        {
            HashAlgorithm algorithm = SHA1.Create();  //or use SHA256.Create();
            return algorithm.ComputeHash(Encoding.UTF8.GetBytes(inputString));
        }

        public static string PasswordAsSha1(string password)
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte b in GetHash(password))
                sb.Append(b.ToString("X2"));

            return sb.ToString().ToLower();
        }
    }
}