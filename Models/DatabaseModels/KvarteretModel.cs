using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public abstract class KvarteretModel 
    {
        [Required]
        public int id { get; set; }
        
        public DateTime opprettet { get; set; }

        public KvarteretModel()
        {
            this.opprettet = DateTime.Now;
        }
    }
}