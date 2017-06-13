using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Grupper : KvarteretModel
    {
        [MaxLength(255)] public string navn { get; set; }
        public string beskrivelse { get; set; }
        public bool aktiv { get; set; }
        [MaxLength(5)] public int aktiv_til_og_med { get; set; }
        [MaxLength(11)] public int? id_overgruppe { get; set; }

        public Grupper() : base()
        {
            
        }
    }
}