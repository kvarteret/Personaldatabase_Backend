using KvarteretBackend.Models.Generic;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Kurs : KvarteretModel
    {
        public string navn { get; set; }
        public string beskrivelse { get; set; }

        public Kurs() : base() { }
    }

    public class KursAddModel : AddModel<Kurs>
    {
        [Required]
        public string navn { get; set; }

        [Required]
        public string beskrivelse { get; set; }

        public override Kurs ToEntity()
        {
            return new Kurs
            {
                navn = navn,
                beskrivelse = beskrivelse
            };
        }
    }

    public class KursUpdateModel : UpdateModel<Kurs>
    {
        [Required]
        public string navn { get; set; }

        [Required]
        public string beskrivelse { get; set; }

        public override Kurs UpdateEntityFromModel(Kurs entity)
        {
            entity.navn = navn;
            entity.beskrivelse = beskrivelse;
            return entity;
        }
    }
}
