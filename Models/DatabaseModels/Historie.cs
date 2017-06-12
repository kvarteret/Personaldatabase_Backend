using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Historie : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(11)] public int id_gruppe { get; set; }
        [MaxLength(11)] public int? id_verv { get; set; }
        [MaxLength(5)] public int semester { get; set; }
        public bool signert_kontrakt { get; set; }
        public DateTime opprettet { get; set; }

        public Historie() 
        {
            this.opprettet = DateTime.Now;
        }

        public Historie(int id_personal, int id_gruppe, int? id_verv, int semester, bool signert_kontrakt) 
        {
            this.id_personal = id_personal;
            this.id_gruppe = id_gruppe;
            this.id_verv = id_verv;
            this.semester = semester;
            this.signert_kontrakt = signert_kontrakt;
        }
    }
}