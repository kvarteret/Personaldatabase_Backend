using KvarteretBackend.Models.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Models.Database
{
    /*
     * Model for registrering av nye frivillige
     * Ansvarlig sender en link til en mail med en token
     * Frivillig får mail og trykker på linken med token
     * Frivllig skriver inn data og sender
     * Ansvarlig går inn på nettsiden og godkjenner
     * Da blir bruker flyttet fra registrering til personal
     */
    public class Registrering : KvarteretModel
    {
        public string token { get; set; }
        public string epost { get; set; }
     }
}
