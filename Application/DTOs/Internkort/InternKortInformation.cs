#nullable enable
using System;
using System.Collections.Generic;

namespace KvarteretBackend.Application.DTOs.Internkort
{
    public class InternKortInformation
    {
        public int Id { get; set; }
        public string Fornavn { get; set; } = null!;
        public string Etternavn { get; set; } = null!;
        public DateTime? Fodselsdato { get; set; }
        public DateTime Opprettet { get; set; }
        public DateTime GyldigTil { get; set; }
        public string? BildeUrl { get; set; }
        public int PingvinPoengSum { get; set; }
        public IEnumerable<InternKortVerv> AktiveVerv { get; set; } = new List<InternKortVerv>();
        public string DagensOrd { get; set; } = null!;
        /// <summary>
        /// Populated only by phone-based login endpoints (LoginWithFirebase, GetInternkortInformationByPhone).
        /// </summary>
        public string? AccessToken { get; set; }
    }

    public class InternKortVerv
    {
        public string Navn { get; set; } = null!;
        public string Gruppe { get; set; } = null!;
        public int? RabattTrinn { get; set; }
        public bool SignertKontrakt { get; set; }
    }
}
