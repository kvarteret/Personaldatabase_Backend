using System;
using System.ComponentModel.DataAnnotations;
using KvarteretBackend.Models.Generic;

namespace KvarteretBackend.Models.Database
{
    public class Personal_Kort : KvarteretModel
    {
        public int id_personal { get; set; }
        public string kortnummer { get; set; }

        public Personal_Kort() : base() { }
    }

    public class PersonalKortAddModel : AddModel<Personal_Kort>
    {
        [Required]
        public int id_personal { get; set; }

        [Required]
        public string kortnummer { get; set; }
    }
}