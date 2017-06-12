using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KvarteretBackend.Models.Database
{
    public class Grupper_Kurs_Kobling
    {
        [Key, Column(Order=0)] [MaxLength(11)] public int id_kurs { get; set; }
        [Key, Column(Order=1)] [MaxLength(11)] public int id_gruppe { get; set; }

        public Grupper_Kurs_Kobling() { }

        public Grupper_Kurs_Kobling(int id_kurs, int id_gruppe) 
        { 
            this.id_kurs = id_kurs;
            this.id_gruppe = id_gruppe;
        }
    }
}