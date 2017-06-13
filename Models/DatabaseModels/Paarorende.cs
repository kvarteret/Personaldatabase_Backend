using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Paarorende : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(512)] public string navn { get; set; }
        [MaxLength(50)] public string telefon { get; set; }

        public Paarorende() : base()
        {
            
        }
    }

    public class PaarorendeUpdateModel : KvarteretModel
    {
        [MaxLength(512)] public string navn { get; set; }
        [MaxLength(50)] public string telefon { get; set; }
    }
}