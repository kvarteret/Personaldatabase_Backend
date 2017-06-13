using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Search
{
    public class AdvancedSearch
    {
        public DateTime? fodselFor { get; set; }
        public DateTime? fodselEtter { get; set; }
        public int? pingvinPoengUnder { get; set; }
        public int? pingvinPoengOver { get; set; }
        public FilterList inkluderGrupper { get; set; }
        public FilterList inkluderNaavaerendeGrupper { get; set; }
        public FilterList ekskluderGrupper { get; set; }
        public FilterList ekskluderNaavaerendeGrupper { get; set; }
        public FilterList inkluderKurs { get; set; }
        public FilterList ekskluderKurs { get; set; }
    }
}