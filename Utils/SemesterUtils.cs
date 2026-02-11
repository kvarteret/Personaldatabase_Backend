using System;

namespace KvarteretBackend.Utils
{
    public static class SemesterUtils
    {
        
        /// <summary>
        /// Semester = Year * 10 + (1 if spring, 2 if fall)
        /// Spring goes from 01/01 to 30/06
        /// Fall goes from 01/07 to 31/12
        /// </summary>
        /// <param name="dateTime"></param>
        /// <returns>"[YEAR][SEMESTER]" ex: "20251"</returns>
        public static int GetCurrentSemester(DateTime? dateTime = null)
        {
            var (year, month, _) = dateTime ?? DateTime.UtcNow;
            var semester = month <= 6 ? 1 : 2;
            return year * 10 + semester;
        }

        /// <summary>
        /// Not sure why this is needed.
        /// I think the intention is to not set semester to a future date.
        /// </summary>
        public static bool IsValidSemester(int semester) =>
            semester > 19900 && semester < GetCurrentSemester() + 1;

        /// <summary>
        /// Converts semester in to string
        /// </summary>
        /// <param name="semester"></param>
        /// <returns>Ex: `2025 Vår` or `2024 Høst`</returns>
        public static string GetSemesterString(int semester)
        {
            if (semester == 0)
            {
                return null;
            }
            var year = (semester / 10).ToString();
            var rest = semester % 10;
            var season = "";
            switch (rest)
            {
                case 1:
                    season = "Vår";
                    break;
                case 2:
                    season = "Høst";
                    break;
            }
            return year + " " + season;
        }
    }
}
