using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Utils
{
    /// <summary>
    /// Small utility class to get a random word for the day.
    /// NB: It will change at 00:00 UTC every day.
    /// TODO: Ensure it does not change before 04:00 norwegian time.
    /// TODO: Add more words.
    /// TODO: Unit test it.
    /// </summary>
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
                "intern",
            };
            var date = DateTime.Today;
            var seed = date.GetHashCode();
            var i = Math.Abs(seed % art.Length);

            return art[i] + "pingvin";
        }
    }
}
