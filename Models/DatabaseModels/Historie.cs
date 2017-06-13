using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KvarteretBackend.Models.Database
{
    public class Historie : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(11)] public int id_gruppe { get; set; }
        [MaxLength(11)] public int? id_verv { get; set; }
        [MaxLength(5)] public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public Historie() : base()
        {
            
        }
    }

<<<<<<< HEAD
    public class HistorieByPerson : KvarteretModel
    {
        public string gruppenavn { get; set; }
        public string verv { get; set; }
        public int pingvinPoeng { get; set; }
        [MaxLength(5)] public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public HistorieByPerson(string gruppenavn, string verv, int pingvinPoeng, int semester, bool signert_kontrakt)
        {
            this.gruppenavn = gruppenavn;
            this.verv = verv;
            this.pingvinPoeng = pingvinPoeng;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }

    public class HistorieByGruppe : KvarteretModel
    {
        public string personnavn { get; set; }
        public string verv { get; set; }
        public string telefon { get; set; }
        public List<Personal_Kort> internkort { get; set; }
        [MaxLength(5)] public int semester { get; set; }
        public bool signert_kontrakt { get; set; }

        public HistorieByGruppe(string personnavn, string verv, string telefon, List<Personal_Kort> internkort, int semester, bool signert_kontrakt)
        {
            this.personnavn = personnavn;
            this.verv = verv;
            this.telefon = telefon;
            this.internkort = internkort;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }



    public class HistorieAddModel
=======
    public class HistorieAddModel: AddModel<Historie> 
>>>>>>> d2a3f60168ea7daf83c328f348df28a9e7ab014d
    {
        [Required]
        [MaxLength(11)]
        public int id_personal { get; set; }

        [Required]
        [ForeignKey("grupper")]
        [MaxLength(11)] public int id_gruppe { get; set; }

        [ForeignKey("verv")]
        [MaxLength(11)] public int? id_verv { get; set; }

        [Required]
        [MaxLength(5)] public int semester { get; set; }

        [Required]
        public bool signert_kontrakt { get; set; }
    }

    public class HistorieUpdateModel : UpdateModel<Historie>
    {
        [ForeignKey("verv")]
        [MaxLength(11)] 
        public int? id_verv { get; set; }

        [Required]
        [MaxLength(5)]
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
}