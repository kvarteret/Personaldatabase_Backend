using KvarteretBackend.Models.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KvarteretBackend.Models.Database
{
    public class Grupper_Admin_Kobling
    {
        [Key, Column(Order=0)] public int id_user { get; set; }
        [Key, Column(Order=1)] public int id_gruppe { get; set; }

        public Grupper_Admin_Kobling() { }

        public Grupper_Admin_Kobling(int id_user, int id_gruppe) 
        { 
            this.id_user = id_user;
            this.id_gruppe = id_gruppe;
        }
    }
}