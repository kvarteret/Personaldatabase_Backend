using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models
{
    public class AdvancedSearch
    {
        public DateTime? fodselFor { get; set; }
        public DateTime? fodselEtter { get; set; }
        public int? pingvinPoengUnder { get; set; }
        public int? pingvinPoengOver { get; set; }
        public int? inkluderGrupper { get; set; }
        public int? inkluderNaavaerendeGrupper { get; set; }
        public int? ekskluderGrupper { get; set; }
        public int? ekskluderNaavaerendeGrupper { get; set; }
        public int? inkluderKurs { get; set; }
        public int? ekskluderKurs { get; set; }
    }
}