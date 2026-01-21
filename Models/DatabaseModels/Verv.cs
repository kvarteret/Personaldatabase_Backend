using KvarteretBackend.Models.Generic;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KvarteretBackend.Models.Database
{
    public class Verv : KvarteretModel
    {
        public string verv { get; set; }
        public int id_gruppe { get; set; }
        [ForeignKey("id_gruppe")]
        public virtual Grupper gruppe { get; set; }    
        public int pingvinpoeng { get; set; }
    }

    public class VervAddModel : AddModel<Verv>
    {
        [Required]
        public string verv { get; set; }

        [Required]
        public int id_gruppe { get; set; }

        [Required]
        public int pingvinpoeng { get; set; }

        public override Verv ToEntity()
        {
            return new Verv
            {
                verv = verv,
                id_gruppe = id_gruppe,
                pingvinpoeng = pingvinpoeng
            };
        }
    }

    public class VervUpdateModel : UpdateModel<Verv>
    {
        [Required]
        public string verv { get; set; }

        [Required]
        public int pingvinpoeng { get; set; }

        public override Verv UpdateEntityFromModel(Verv entity)
        {
            entity.verv = verv;
            entity.pingvinpoeng = pingvinpoeng;
            entity.opprettet = DateTime.UtcNow;
            return entity;
        }
    }
}
