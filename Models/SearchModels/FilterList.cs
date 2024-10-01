#nullable enable
using System.Collections.Generic;

namespace KvarteretBackend.Models.Search
{
    public class FilterList
    {
        public List<int> ids { get; set; }
        public bool conjunction { get; set; }
    }
}