using System;
using System.Security.Cryptography;
using System.Text;

namespace KvarteretBackend.Utils
{
    public class PasswordUtil
    {
        public static string CreatePassword()
        {
            const string valid = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
            StringBuilder newPassword = new StringBuilder();
            Random rnd = new Random();
            int length = 10;
            while (0 < length--)
            {
                newPassword.Append(valid[rnd.Next(valid.Length)]);
            }

            return newPassword.ToString();
        }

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