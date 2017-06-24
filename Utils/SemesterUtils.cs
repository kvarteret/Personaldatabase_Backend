using System;

namespace KvarteretBackend.Utils
{
    public class SemesterUtils
    {
        // Semester = Year * 10 + (1 if spring, 2 if fall)
        // Spring goes from 1/12 to 31/5
        // Fall goes from 1/6 to 30/11
        public static int GetCurrentSemester()
        {
            int result = DateTime.Now.Year * 10 + 1;
            if (DateTime.Now.Month > 5) result ++;
            if (DateTime.Now.Month > 11) result = result + 9;
            return result;
        }

        public static bool IsValidSemester(int semester)
        {
            return semester > 19900 && semester < GetCurrentSemester() + 1;
        }

        public static string GetSemesterString(int semester)
        {
            if (semester == 0)
            {
                return null;
            }
            string year = (semester / 10).ToString();
            int rest = semester % 10;
            string season = "";
            switch (rest)
            {
                case 1:
                    season = "Vår";
                    break;
                case 2:
                    season = "Høst";
                    break;
                default:
                    break;
            }
            return year + " " + season;
        }

    }
}