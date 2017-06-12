using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Personal_Bilde
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(40)] public string sha1 { get; set; }
        [MaxLength(5)] public string filetype { get; set; }
        public DateTime opprettet { get; set; }

        public Personal_Bilde() 
        {
            this.opprettet = DateTime.Now;
        }

        public Personal_Bilde(int id_personal, string sha1, string filetype) 
        {
            this.id_personal = id_personal;
            this.sha1 = sha1;
            this.filetype = filetype;
        }
    }
}