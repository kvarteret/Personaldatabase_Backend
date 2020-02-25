using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Utils
{
    public static class DagensOrd
    {
        public static string GetDagensOrd()
        {
            string[] art =
            {
                "bug",
                "mordi",
                "adelie",
                "bøyle",
                "dverg",
                "galápagos",
                "gulltop",
                "guløye",
                "horn",
                "humboldt",
                "hvitkinn",
                "kap",
                "keiser",
                "klippehopper",
                "konge",
                "langdusk",
                "magellan",
                "ring",
                "skog",
                "snares",
                "kode",
                "pode",
                "smart",
                "humor",
                "jule",
                "fjøs",
                "øl",
                "vin",
                "løpe",
                "steke",
                "party",
                "intern"
            };
            var date = DateTime.Today;
            int seed = date.GetHashCode();
            int i = Math.Abs(seed % art.Length);

            return art[i] + "pingvin";
        }
    }
}
