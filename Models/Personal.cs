using System;
using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class Personal : KvarteretModel
    {
        [MaxLength(255)] public string fornavn { get; set; }

        [MaxLength(255)] public string etternavn { get; set; }

        [MaxLength(512)] public string fullt_navn { get; set; }

        [MaxLength(11)] public int? brukerkonto { get; set; }

        [MaxLength(1024)] public string e_post { get; set; }

        [MaxLength(11)] public int? arb_status { get; set; }

        [MaxLength(1)] public string kjonn { get; set; }

        public DateTime? fodselsdato { get; set; }

        [MaxLength(128)] public string gateadresse { get; set; }

        [MaxLength(11)] public int? postnummerid { get; set; }

        [MaxLength(50)] public string telefon { get; set; }

        public DateTime opprettet { get; set; }

        /// <summary>
        /// Empty constructor for entity framework.
        /// </summary>
        public Personal() { 
            this.opprettet = DateTime.Now;
        }

        /// <summary>
        /// Constructor for creating ingoing entities.
        /// </summary>
        public Personal(string fornavn, string etternavn, string fullt_navn, int? brukerkonto, string e_post, int? arb_status,
                        string kjonn, DateTime? fodselsdato, string gateadresse, int? postnummerid, string telefon)
        {
            this.fornavn = fornavn;
            this.etternavn = etternavn;
            this.fullt_navn = fullt_navn;
            this.brukerkonto = brukerkonto;
            this.e_post = e_post;
            this.arb_status = arb_status;
            this.kjonn = kjonn;
            this.fodselsdato = fodselsdato;
            this.gateadresse = gateadresse;
            this.postnummerid = postnummerid;
            this.telefon = telefon;
            this.opprettet = DateTime.Now;
        }
    }

    public class PersonalListItem : KvarteretModel
    {
        [MaxLength(512)] public string fullt_navn { get; set; }

        public DateTime? fodselsdato { get; set; }

        [MaxLength(50)] public string telefon { get; set; }

        public PersonalListItem(int id, string fullt_navn, DateTime? fodselsdato, string telefon)
        {
            this.id = id;
            this.fullt_navn = fullt_navn;
            this.fodselsdato = fodselsdato;
            this.telefon = telefon;
        }
    }
}