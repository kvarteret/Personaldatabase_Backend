using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KvarteretBackend.Models.Generic;

namespace KvarteretBackend.Models.Database
{
    public class Historie : KvarteretModel
    {
        public int id_personal { get; set; }
        public int id_gruppe { get; set; }
        public int? id_verv { get; set; }
        public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public Historie() : base() { }
    }

    public class HistorieAddModel: AddModel<Historie> 
    {
        [Required]
        public int id_personal { get; set; }

        [Required]
        public int id_gruppe { get; set; }

        [Required]
        public int? id_verv { get; set; }

        [Required]
        public int semester { get; set; }

        [Required]
        public bool signert_kontrakt { get; set; }
    }

    public class HistorieUpdateModel : UpdateModel<Historie>
    {
        [Required]
        public int? id_verv { get; set; }

        [Required]
        public int semester { get; set; }

        [Required]
        public bool signert_kontrakt { get; set; }

        public override Historie UpdateEntityFromModel(Historie entity)
        {
            entity.id_verv = id_verv;
            entity.semester = semester;
            entity.signert_kontrakt = signert_kontrakt;
            return entity;
        }
    }

    public class HistorieListItemForPersonal : KvarteretModel
    {
        public string gruppenavn { get; set; }
        public string verv { get; set; }
        public int pingvinPoeng { get; set; }
        public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public HistorieListItemForPersonal(string gruppenavn, string verv, int pingvinPoeng, int semester, bool signert_kontrakt)
        {
            this.gruppenavn = gruppenavn;
            this.verv = verv;
            this.pingvinPoeng = pingvinPoeng;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }

    public class HistorieListItemForGruppe : KvarteretModel
    {
        public string personnavn { get; set; }
        public string verv { get; set; }
        public string telefon { get; set; }
        public List<Personal_Kort> internkort { get; set; }
        public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public HistorieListItemForGruppe(string personnavn, string verv, string telefon, List<Personal_Kort> internkort, int semester, bool signert_kontrakt)
        {
            this.personnavn = personnavn;
            this.verv = verv;
            this.telefon = telefon;
            this.internkort = internkort;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }
}