using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Historie_Kurs : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(11)] public int id_kurs { get; set; }
        [MaxLength(5)] public int gjennomfort_dato { get; set; }
        public DateTime opprettet { get; set; }

        public Historie_Kurs() 
        {
            this.opprettet = DateTime.Now;
        }

        public Historie_Kurs(int id_personal, int id_kurs, int gjennomfort_dato) 
        {
            this.id_personal = id_personal;
            this.id_kurs = id_kurs;
            this.gjennomfort_dato = gjennomfort_dato;
        }
    }
}