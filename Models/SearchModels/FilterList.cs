using System.Collections.Generic;

namespace KvarteretBackend.Models
{
    public class FilterList
    {
        public List<int> ids { get; set; }
        public bool conjunction { get; set; }
    }
}