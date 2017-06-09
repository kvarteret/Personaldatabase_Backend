using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.IdentityTesting
{
    public class RegisterModel
    {
        [Required] public string Brukernavn { get; set; }

        [Required] public string Passord { get; set; }

        [Required] public string Epost { get; set; }
    }

    public class LoginModel
    {
        [Required] public string Brukernavn { get; set; }

        [Required] public string Passord { get; set; }

        public bool RememberMe { get; set; }
    }
}