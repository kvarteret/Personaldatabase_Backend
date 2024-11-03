using System.Collections.Generic;

namespace KvarteretBackend.Utils
{
    /// <summary>
    /// Manages Trinn-related operations and data.
    /// </summary>
    public static class TrinnManager
    {
        private static readonly HashSet<string> Trinn1Grupper = new()
        {//Disse ligger vel egentlig ikke i databasen eller gjr de?
            "Student"
        };

        private static readonly HashSet<string> Trinn2Grupper = new()
        {
            "Studentkoret Blandede Akademikere",
            "Mannskoret Arme Riddere",
            "Studinekoret Sirenene",
            "HF-Revyen"
        };

        private static readonly HashSet<string> Trinn3Grupper = new()
        {
            "Vakt",
            "Kraftetaten",
            "PR-etaten",
            "Markedsgruppen",
            "Produksjonsgruppen",
            "Romvesenet",
            "Rettsvesenet",
            "Personalgruppen"
        };

        private static readonly HashSet<string> Trinn4Grupper = new()
        {

        };

        public static int GetTrinnForGruppe(string gruppeNavn)
        {
            if (Trinn4Grupper.Contains(gruppeNavn)) return 4;
            if (Trinn3Grupper.Contains(gruppeNavn)) return 3;
            if (Trinn2Grupper.Contains(gruppeNavn)) return 2;
            if (Trinn1Grupper.Contains(gruppeNavn)) return 1;
            return 1; // Default til trinn 1
        }
    }
}
