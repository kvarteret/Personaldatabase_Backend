using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KvarteretBackend.Models.Database
{
    public class Administrator_Restriksjoner
    {
        [Key, Column(Order=0)] [MaxLength(11)] public int id_administrator { get; set; }
        [Key, Column(Order=1)] [MaxLength(11)] public int id_gruppe { get; set; }

        public Administrator_Restriksjoner() { }

        public Administrator_Restriksjoner(int id_administrator, int id_gruppe) {
            this.id_administrator = id_administrator;
            this.id_gruppe = id_gruppe;
        }
    }
}
