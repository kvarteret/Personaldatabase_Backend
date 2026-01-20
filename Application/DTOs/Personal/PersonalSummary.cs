using System;

namespace KvarteretBackend.Application.DTOs.Personal
{
    /// <summary>
    /// Summary view of a person for list displays.
    ///
    /// Why: Lighter than full entity, contains only what's needed for lists.
    /// </summary>
    public class PersonalSummary
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string? Phone { get; set; }
        public DateTime? BirthDate { get; set; }
        public int TotalPingvinpoeng { get; set; }
        public string? LastSemester { get; set; }
    }
}
