using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Verv : KvarteretModel
    {
        [MaxLength(255)] public string verv { get; set; }
        [MaxLength(11)] public int id_gruppe { get; set; }
        [MaxLength(11)] public int pingvinpoeng { get; set; }

        public Verv() : base()
        {
            
        }
    }
}