namespace KvarteretBackend.Models
{
    public class Email
    {
        public string EmailSmtp { get; set; }
        public string EmailAddress { get; set; }
        public string EmailPassword { get; set; }
        public bool RequiresAuth { get; set; }
    }
}