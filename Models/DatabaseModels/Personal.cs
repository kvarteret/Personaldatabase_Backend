using KvarteretBackend.Models.Generic;
using KvarteretBackend.Utils;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    // PersonalAbstract is used to avoid discriminator field
    public abstract class PersonalAbstract : KvarteretModel
    {
        public string fornavn { get; set; }
        public string etternavn { get; set; }
        public int? brukerkonto { get; set; }
        public string epost { get; set; }
        public int? arb_status { get; set; }
        public string kjonn { get; set; }
        public DateTime? fodselsdato { get; set; }
        public string gateadresse { get; set; }
        public string? postnummerid { get; set; }
        public string telefon { get; set; }
        
        /// <summary>
        /// Used for digital internbevis in order to let the user access name, picture, active verv and pingvinPoengSum
        /// from the frontend without having to setup manual username and password.
        /// </summary>
        public string? InternKortAccessToken { get; set; }

        public PersonalAbstract() : base() { }

        public string GetFullName() => fornavn + " " + etternavn;
    }
    public class Personal : PersonalAbstract
    {
        public virtual IEnumerable<Historie> historie { get; set; }
    }

    public class PersonalAddModel : AddModel<Personal>
    {
        [Required]
        public string fornavn { get; set; }

        [Required]
        public string etternavn { get; set; }

        public string epost { get; set; }

        [Required]
        public string kjonn { get; set; }

        public string fodselsdato { get; set; }

        public string gateadresse { get; set; }

        public string? postnummerid { get; set; }

        public string telefon { get; set; }

        public override Personal ToEntity()
        {
            return new Personal
            {
                fornavn = fornavn,
                etternavn = etternavn,
                epost = epost,
                kjonn = kjonn,
                fodselsdato = string.IsNullOrWhiteSpace(fodselsdato)
                    ? null
                    : DateTime.Parse(fodselsdato),
                gateadresse = gateadresse,
                postnummerid = postnummerid,
                telefon = telefon
            };
        }
    }

    public class PersonalUpdateModel : UpdateModel<Personal>
    {
        [Required]
        public string fornavn { get; set; }

        [Required]
        public string etternavn { get; set; }

        public string epost { get; set; }

        [Required]
        public string kjonn { get; set; }

        public string fodselsdato { get; set; }

        public string gateadresse { get; set; }

        public string? postnummerid { get; set; }

        public string telefon { get; set; }

        public override Personal UpdateEntityFromModel(Personal entity)
        {
            entity.fornavn = fornavn;
            entity.etternavn = etternavn;
            entity.epost = epost;
            entity.kjonn = kjonn;
            entity.fodselsdato = DateTime.Parse(fodselsdato);
            entity.gateadresse = gateadresse;
            entity.telefon = telefon;
            entity.postnummerid = postnummerid;
            
            return entity;
        }
    }

    public class PersonalListItemModel : KvarteretModel
    {
        public string fornavn { get; set; }

        public string etternavn { get; set; }

        public int pingvinPoengSum { get; set; }

        public string sisteSemester { get; set; }

        public DateTime? fodselsdato { get; set; }

        public string telefon { get; set; }

        public PersonalListItemModel(int id, string fornavn, string etternavn, int pingvinPoengSum, int sisteSemester, DateTime? fodselsdato, string telefon)
        {
            this.id = id;
            this.fornavn = fornavn;
            this.etternavn = etternavn;
            this.pingvinPoengSum = pingvinPoengSum;
            this.sisteSemester = SemesterUtils.GetSemesterString(sisteSemester);
            this.fodselsdato = fodselsdato;
            this.telefon = telefon;
        }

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
