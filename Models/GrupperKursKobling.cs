using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class Grupper_Kurs_Kobling
    {
        [MaxLength(11)] public int id_kurs { get; set; }

        [MaxLength(11)] public int id_gruppe { get; set; }

        public Grupper_Kurs_Kobling() { }

        public Grupper_Kurs_Kobling(int id_kurs, int id_gruppe) 
        { 
            this.id_kurs = id_kurs;
            this.id_gruppe = id_gruppe;
        }
    }
}