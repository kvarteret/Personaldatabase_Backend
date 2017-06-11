using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Kurs : KvarteretModel
    {
        [MaxLength(128)] public string navn { get; set; }
        [MaxLength(1024)] public string beskrivelse { get; set; }
        public DateTime opprettet { get; set; }

        public Kurs() 
        {
            this.opprettet = DateTime.Now;
        }

        public Kurs(string navn, string beskrivelse) 
        { 
            this.navn = navn;
            this.beskrivelse = beskrivelse;
        }
    }
}