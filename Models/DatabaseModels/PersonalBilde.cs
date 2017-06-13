using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Personal_Bilde
    {
        public int id_personal { get; set; }
        public string sha1 { get; set; }
        public string filetype { get; set; }
        public DateTime opprettet { get; set; }

        public Personal_Bilde() 
        {
            this.opprettet = DateTime.Now;
        }
    }
}