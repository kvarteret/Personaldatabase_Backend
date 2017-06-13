using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

    public class HistorieAddModel : AddModel<Historie> 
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
}