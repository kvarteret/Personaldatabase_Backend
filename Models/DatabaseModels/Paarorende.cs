using System;
using System.ComponentModel.DataAnnotations;
using KvarteretBackend.Models.Generic;

namespace KvarteretBackend.Models.Database
{
    public class Paarorende : KvarteretModel
    {
        public int id_personal { get; set; }
        public string navn { get; set; }
        public string telefon { get; set; }

        public Paarorende() : base() { }
    }

    public class PaarorendeAddModel : AddModel<Paarorende>
    {
        [Required]
        public int id_personal { get; set; }

        [Required]
        public string navn { get; set; }

        [Required]
        public string telefon { get; set; }
    }

    public class PaarorendeUpdateModel : UpdateModel<Paarorende>
    {
        [Required]
        public string navn { get; set; }
        
        [Required]
        public string telefon { get; set; }

        public override Paarorende UpdateEntityFromModel(Paarorende entity)
        {
            entity.navn = navn;
            entity.telefon = telefon;
            return entity;
        }
    }
}