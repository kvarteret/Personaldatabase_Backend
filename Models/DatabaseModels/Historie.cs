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

        public Historie() : base()
        {
            
        }
    }

    public class HistorieAddModel: AddModel<Historie> 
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