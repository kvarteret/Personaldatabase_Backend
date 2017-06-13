using System;
using System.ComponentModel.DataAnnotations;
using KvarteretBackend.Models.Generic;

namespace KvarteretBackend.Models.Database
{
    public class Grupper : KvarteretModel
    {
        public string navn { get; set; }
        public string beskrivelse { get; set; }
        public bool aktiv { get; set; }
        public int aktiv_til_og_med { get; set; }
        public int? id_overgruppe { get; set; }

        public Grupper() : base() { }
    }

    public class GrupperAddModel : AddModel<Grupper>
    {
        [Required]
        public string navn { get; set; }

        [Required]
        public string beskrivelse { get; set; }
    }

    public class GrupperUpdateModel : UpdateModel<Grupper>
    {
        [Required]
        public string navn { get; set; }

        [Required]
        public string beskrivelse { get; set; }

        public bool aktiv { get; set; }

        public int aktiv_til_og_med { get; set; }

        public int? id_overgruppe { get; set; }

        public override Grupper UpdateEntityFromModel(Grupper entity)
        {
            entity.navn = navn;
            entity.beskrivelse = beskrivelse;
            entity.aktiv = aktiv;
            entity.aktiv_til_og_med = aktiv_til_og_med;
            entity.id_overgruppe = id_overgruppe;            
            return entity;
        }
    }
}