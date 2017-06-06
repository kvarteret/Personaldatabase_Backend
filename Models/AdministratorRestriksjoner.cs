using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class Administrator_Restriksjoner
    {
        [MaxLength(11)] public int id_administrator { get; set; }

        [MaxLength(11)] public int id_gruppe { get; set; }

        public Administrator_Restriksjoner() { }

        public Administrator_Restriksjoner(int id_administrator, int id_gruppe) {
            this.id_administrator = id_administrator;
            this.id_gruppe = id_gruppe;
        }
    }
}