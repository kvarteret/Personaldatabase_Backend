using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Paarorende : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(512)] public string navn { get; set; }
        [MaxLength(50)] public string telefon { get; set; }
        public DateTime opprettet { get; set; }

        public Paarorende() 
        {
            this.opprettet = DateTime.Now;
        }

        public Paarorende(int id_personal, string navn, string telefon)
        {
            this.id_personal = id_personal;
            this.navn = navn;
            this.telefon = telefon;
        }
    }

    public class PaarorendeUpdateModel : KvarteretModel
    {
        [MaxLength(512)] public string navn { get; set; }
        [MaxLength(50)] public string telefon { get; set; }
    }
}