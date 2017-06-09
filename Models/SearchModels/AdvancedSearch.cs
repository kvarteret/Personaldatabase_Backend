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
        public int? inkluderGruppe { get; set; }
        public int? inkluderNaavaerendeGruppe { get; set; }
        public int? ekskluderGruppe { get; set; }
        public int? ekskluderNaavaerendeGruppe { get; set; }
        public int? inkluderKurs { get; set; }
        public int? ekskluderKurs { get; set; }
    }
}