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
        public DateTime opprettet { get; set; }
        [MaxLength(11)] public int? id_overgruppe { get; set; }

        public Grupper() 
        {
            this.opprettet = DateTime.Now;
        }

        public Grupper(string navn, string beskrivelse, bool aktiv, int aktiv_til_og_med, int? id_overgruppe) 
        {
            this.navn = navn;
            this.beskrivelse = beskrivelse;
            this.aktiv = aktiv;
            this.aktiv_til_og_med = aktiv_til_og_med;
            this.id_overgruppe = id_overgruppe;
        }
    }
}