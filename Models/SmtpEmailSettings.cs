namespace KvarteretBackend.Models
{
    public class SmtpEmailSettings
    {
        /// <summary>
        /// For Gmail, use smtp.gmail.com
        /// </summary>
        public string Server { get; set; }
        /// <summary>
        /// Example: "Kvarteret Internbevis"
        /// </summary>
        public string SenderName { get; set; }
        /// <summary>
        /// Example: noreply@kvarteret.no
        /// </summary>
        public string SenderEmail { get; set; }
        /// <summary>
        /// Example: noreply@kvarteret.no
        /// </summary>
        public string Account { get; set; }
        /// <summary>
        /// When using Gmail, you need to generate an app password
        /// See https://stackoverflow.com/a/72553420/5583278
        /// </summary>
        public string Password { get; set; }
    }
}