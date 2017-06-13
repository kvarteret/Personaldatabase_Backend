using System;
using System.Collections;
using System.ComponentModel.DataAnnotations;
using KvarteretBackend.Models.Generic;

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

        public string GetFullName()
        {
            return fornavn + " " + etternavn;
        }
        
        public Personal() : base()
        {
            
        }
    }

    public class PersonalUpdateModel : UpdateModel<Personal>
    {
        [Required]
        [MaxLength(255)] 
        public string fornavn { get; set; }

        [Required]
        [MaxLength(255)] 
        public string etternavn { get; set; }

        [Required]
        [MaxLength(1024)] 
        public string epost { get; set; }

        [Required]
        [MaxLength(1)] 
        public string kjonn { get; set; }

        [Required]
        public string fodselsdato { get; set; }

        [Required]
        [MaxLength(128)] 
        public string gateadresse { get; set; }
        
        [Required]
        [MaxLength(11)] 
        public string postnummerid { get; set; }

        [Required]
        [MaxLength(50)] 
        public string telefon { get; set; }

        public override Personal UpdateEntityFromModel(Personal entity)
        {
            entity.fornavn = fornavn;
            entity.etternavn = etternavn;
            entity.epost = epost;
            entity.kjonn = kjonn;
            entity.fodselsdato = DateTime.Parse(fodselsdato);
            entity.gateadresse = gateadresse;
            entity.postnummerid = Int32.Parse(postnummerid);
            entity.telefon = telefon;
            return entity;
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
}