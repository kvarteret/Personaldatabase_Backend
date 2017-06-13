using System;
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
    }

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



    public class HistorieAddModel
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

    public class HistorieUpdateModel
    {
        [ForeignKey("verv")]
        [MaxLength(11)] 
        public int? id_verv { get; set; }

        [Required]
        [MaxLength(5)]
        public int semester { get; set; }

        [Required]
        public bool signert_kontrakt { get; set; }

        public Historie UpdateEntityFromModel(Historie entity)
        {
            entity.id_verv = id_verv;
            entity.semester = semester;
            entity.signert_kontrakt = signert_kontrakt;
            return entity;
        }
    }
}