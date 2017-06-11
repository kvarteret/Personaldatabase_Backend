using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Verv : KvarteretModel
    {
        [MaxLength(255)] public string verv { get; set; }
        [MaxLength(11)] public int id_gruppe { get; set; }
        [MaxLength(11)] public int pingvinpoeng { get; set; }
        public DateTime opprettet { get; set; }

        public Verv()
        {
            this.opprettet = DateTime.Now;
        }

        public Verv(string verv, int id_gruppe, int pingvinpoeng) 
        {
            this.verv = verv;
            this.id_gruppe = id_gruppe;
            this.pingvinpoeng = pingvinpoeng;
        }
    }
}