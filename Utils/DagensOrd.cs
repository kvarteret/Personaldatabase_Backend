using System;

namespace KvarteretBackend.Utils
{
    /// <summary>
    /// Small utility class to get a random word for the day.
    /// </summary>
    public static class DagensOrd
    {
        private static readonly string[] species =
            [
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
                "party",
                "intern",
                "kaffe",
                "te",
                "kake",
                "pizza",
                "burger",
                "pasta",
                "taco",
                "sushi",
                "standup",
                "konsert",
                "quiz",
                "mikro",
                "økonomi",
                "fysikk",
                "matte",
                "kjemi",
                "biologi",
                "informatikk",
                "humaniora",
                "kor",
                "mugge",
            ];

        /// <summary>
        /// Get a random penguin word for the day.
        /// </summary>
        /// <returns>Ex: `bøylepingvin`</returns>
        public static string GetDagensOrd()
        {
            DateTime utcNow = DateTime.UtcNow;
            DateTime today = utcNow.Date;

            // Ensure the word does not change before 05:00 UTC
            if (utcNow < today.AddHours(5))
            {
                today = today.AddDays(-1);
            }

            Random random = new(today.GetHashCode());
            int index = random.Next(species.Length);


            return species[index] + "pingvin";
        }
    }
}
