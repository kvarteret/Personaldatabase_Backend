using System;
using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Personal : KvarteretModel
    {
        [MaxLength(255)] public string fornavn { get; set; }
        [MaxLength(255)] public string etternavn { get; set; }
        [MaxLength(11)] public int? brukerkonto { get; set; }
        [MaxLength(1024)] public string epost { get; set; }
        [MaxLength(11)] public int? arb_status { get; set; }
        [MaxLength(1)] public string kjonn { get; set; }
        public DateTime? fodselsdato { get; set; }
        [MaxLength(128)] public string gateadresse { get; set; }
        [MaxLength(11)] public int? postnummerid { get; set; }
        [MaxLength(50)] public string telefon { get; set; }

<<<<<<< HEAD
        public string GetFullName()
        {
            return fornavn + " " + etternavn;
=======
        public Personal() : base()
        {
            
>>>>>>> d2a3f60168ea7daf83c328f348df28a9e7ab014d
        }
    }

    public class PersonalListItemModel : KvarteretModel
    {
        [MaxLength(512)] public string fornavn { get; set; }

        [MaxLength(512)] public string etternavn { get; set; }

        public DateTime? fodselsdato { get; set; }

        [MaxLength(50)] public string telefon { get; set; }

        public PersonalListItemModel(int id, string fornavn, string etternavn, DateTime? fodselsdato, string telefon)
        {
            this.id = id;
            this.fornavn = fornavn;
            this.etternavn = etternavn;
            this.fodselsdato = fodselsdato;
            this.telefon = telefon;
        }
    }

    public class PersonalUpdateModel : KvarteretModel
    {
        [MaxLength(255)] public string fornavn { get; set; }
        [MaxLength(255)] public string etternavn { get; set; }
        [MaxLength(1024)] public string epost { get; set; }
        [MaxLength(1)] public string kjonn { get; set; }
        public string fodselsdato { get; set; }
        [MaxLength(128)] public string gateadresse { get; set; }
        [MaxLength(11)] public string postnummerid { get; set; }
        [MaxLength(50)] public string telefon { get; set; }

        // [MaxLength(11)] public int? brukerkonto { get; set; }
        // [MaxLength(11)] public int? arb_status { get; set; }

        public Personal UpdateEntityFromModel(Personal entity)
        {
            if (fornavn != null) entity.fornavn = fornavn;
            if (etternavn != null) entity.etternavn = etternavn;
            if (epost != null) {
                if (epost.Trim().Equals("")) entity.epost = null;
                else entity.epost = epost;
            }
            if (kjonn != null) entity.kjonn = kjonn;
            if (fodselsdato != null)
            {
                if (fodselsdato.Trim().Equals("")) entity.fodselsdato = null; 
                else entity.fodselsdato = DateTime.Parse(fodselsdato);
            } 
            if (gateadresse != null) {
                if (gateadresse.Trim().Equals("")) entity.gateadresse = null;
                else entity.gateadresse = gateadresse;
            } 
            if (postnummerid != null) {
                if (postnummerid.Trim().Equals("")) entity.postnummerid = null;
                else entity.postnummerid = Int32.Parse(postnummerid);
            }
            if (telefon != null) {
                if (telefon.Trim().Equals("")) entity.telefon = null;
                else entity.telefon = telefon;
            }
            return entity;
        }
    }
}