using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KvarteretBackend.Models.Database
{
    public class Administratorer : KvarteretModel
    {
        [MaxLength(64)] public string brukernavn { get; set; }
        [MaxLength(255)] public string navn { get; set; }
        [NotMapped] public string passord { get; set; } // Only used for sha1-conversion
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
        public Administratorer()
        {
            this.logintype = 1;
            this.sist_login = DateTime.Now;
            this.opprettet = DateTime.Now;
        }

        /// <summary>
        /// Constructor for ingoing entities.
        /// </summary>
        public Administratorer(string brukernavn, string navn, int status, string passord_sha1, int logintype, string epost)
        {
            this.brukernavn = brukernavn;
            this.navn = navn;
            this.status = status;
            this.passord_sha1 = passord_sha1;
            this.logintype = logintype;
            this.epost = epost;

            this.sist_login = DateTime.Now;
            this.opprettet = DateTime.Now;
        }
    }

    public class AdminViewModel : KvarteretModel
    {
        [MaxLength(64)] public string brukernavn { get; set; }
        [MaxLength(255)] public string navn { get; set; }
        [MaxLength(11)] public int status { get; set; }
        [MaxLength(11)] public int logintype { get; set; }
        [MaxLength(1024)] public string epost { get; set; }

        public AdminViewModel(int id, string brukernavn, string navn, int status, int logintype, string epost)
        {
            this.id = id;
            this.brukernavn = brukernavn;
            this.navn = navn;
            this.status = status;
            this.logintype = logintype;
            this.epost = epost;
        }
    }
}