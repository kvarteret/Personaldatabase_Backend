using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class Administratorer : KvarteretModel
    {
        [MaxLength(64)] public string brukernavn { get; set; }
        [MaxLength(255)] public string navn { get; set; }
        [MaxLength(40)] public string passord_sha1 { get; set; }
        [MaxLength(11)] public int status { get; set; }
        public DateTime sist_login { get; set; }
        [MaxLength(11)] public int ikke_godkjent_logins { get; set; }
        [MaxLength(11)] public int logintype { get; set; }
        [MaxLength(1024)] public string epost { get; set; }
        public DateTime opprettet { get; set; }

        /// <summary>
        /// Empty constructor for entity framework.
        /// </summary>
        public Administratorer() { }

        /// <summary>
        /// Constructor for outgoing entities.
        /// </summary>
        public Administratorer(int id, string brukernavn, string navn, int logintype, string epost)
        {
            this.id = id;
            this.brukernavn = brukernavn;
            this.navn = navn;
            this.logintype = logintype;
            this.epost = epost;
        }

        /// <summary>
        /// Constructor for ingoing entities.
        /// </summary>
        public Administratorer(string brukernavn, string navn, string passord_sha1, int logintype, string epost)
        {
            this.brukernavn = brukernavn;
            this.navn = navn;
            this.passord_sha1 = passord_sha1;
            this.logintype = logintype;
            this.epost = epost;
        }
    }
}