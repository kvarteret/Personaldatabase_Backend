using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class Personal_Kort : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }

        [MaxLength(15)] public string kortnummer { get; set; }

        public DateTime opprettet { get; set; }

        public Personal_Kort() { }

        public Personal_Kort(int id_personal, string kortnummer)
        {
            this.id_personal = id_personal;
            this.kortnummer = kortnummer;
        }
    }
}