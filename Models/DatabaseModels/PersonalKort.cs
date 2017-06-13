using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Personal_Kort : KvarteretModel
    {
        public int id_personal { get; set; }
        public string kortnummer { get; set; }

        public Personal_Kort() : base() { }
    }
}