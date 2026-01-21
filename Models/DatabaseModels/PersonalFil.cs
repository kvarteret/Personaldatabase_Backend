using KvarteretBackend.Models.Generic;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class PersonalFil : KvarteretModel
    {
        public int id_personal { get; set; }
        public int? gruppekobling { get; set; }
        public string filename { get; set; }
        public string filetype { get; set; }

        public PersonalFil() : base() { }

        public PersonalFil(int id_personal, int? gruppekobling, string filename, string filetype) : base()
        {
            this.id_personal = id_personal;
            this.gruppekobling = gruppekobling;
            this.filename = filename;
            this.filetype = filetype;
        }
    }

    public class PersonalFilAddModel : AddModel<PersonalFil>
    {
        [Required]
        public int id_personal { get; set; }
        public int? gruppekobling { get; set; }
        [Required]
        public string filename { get; set; }
        [Required]
        public string filetype { get; set; }

        public override PersonalFil ToEntity()
        {
            return new PersonalFil
            {
                id_personal = id_personal,
                gruppekobling = gruppekobling,
                filename = filename,
                filetype = filetype
            };
        }
    }

}
