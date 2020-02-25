using System;
using System.Collections.Generic;

namespace KvarteretBackend.Models.GenericModels
{
    public class PersonalKortInfo
    {
        public int id { get; set; }
        public string fornavn { get; set; }
        public string etternavn { get; set; }
        public string epost { get; set; }
        public int semester { get; set; }
        public string gruppenavn { get; set; }
        public int pingvinpoeng { get; set; }
        public DateTime? fodselsdato { get; set; }
        public string dagensOrd { get; set; }
    }
}
