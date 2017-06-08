using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class AdvancedSearch
    {
        public string fornavn { get; set; }
        public string etternavn { get; set; }
        public DateTime fodselFør { get; set; }
        public DateTime fodlselEtter { get; set; }
        public string epost { get; set; }
        public int pingvinPoengUnder { get; set; }
        public int pingvinPoengOver { get; set; }
        public int inkluderGrupper { get; set; }
        public int inkluderNåværendeGrupper { get; set; }
        public int ekskluderGrupper { get; set; }
        public int ekskluderNåværendeGrupper { get; set; }
        public int inkluderKurs { get; set; }
        public int ekskluderKurs { get; set; }
    }
}