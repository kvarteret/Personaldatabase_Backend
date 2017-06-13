using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Database
{
    public class Historie_Kurs : KvarteretModel
    {
        [MaxLength(11)] public int id_personal { get; set; }
        [MaxLength(11)] public int id_kurs { get; set; }
        [MaxLength(5)] public int gjennomfort_dato { get; set; }

        public Historie_Kurs() : base()
        {
            
        }
    }

    public class Historie_KursListItem : KvarteretModel
    {
        public string personnavn { get; set; }
        public int semester { get; set; }

        public Historie_KursListItem(string personnavn, int semester)
        {
            this.personnavn = personnavn;
            this.semester = semester;
        }
    }

}