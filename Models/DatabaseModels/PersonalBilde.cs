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

        public Personal_Bilde(int id_personal, string sha1, string filetype)
        {
            this.id_personal = id_personal;
            this.sha1 = sha1;
            this.filetype = filetype;
            this.opprettet = DateTime.Now;
        }
    }

    public class Bilde
    {
        public string base64 { get; set; }
        public string filetype { get; set; }

        public Bilde(string base64, string filetype)
        {
            this.base64 = base64;
            this.filetype = filetype;
        }
    }
}