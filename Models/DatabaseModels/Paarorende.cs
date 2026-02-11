using KvarteretBackend.Models.Generic;
using System.ComponentModel.DataAnnotations;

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

        public override Paarorende ToEntity()
        {
            return new Paarorende
            {
                id_personal = id_personal,
                navn = navn,
                telefon = telefon
            };
        }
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
