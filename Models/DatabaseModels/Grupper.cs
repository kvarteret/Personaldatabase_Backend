using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Grupper : KvarteretModel
    {
        public string navn { get; set; }
        public string beskrivelse { get; set; }
        public bool aktiv { get; set; }
        public int aktiv_til_og_med { get; set; }
        public int? id_overgruppe { get; set; }

        public Grupper() : base()
        {
            
        }
    }
}