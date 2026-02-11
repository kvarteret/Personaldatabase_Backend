using System;
using System.Collections.Generic;

namespace KvarteretBackend.Application.DTOs.Personal
{
    /// <summary>
    /// Detailed view of a person including history and relationships.
    /// </summary>
    public class PersonalDetails
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string? Phone { get; set; }
        public DateTime? BirthDate { get; set; }
        public string Gender { get; set; }
        public string? StreetAddress { get; set; }
        public string? PostalCode { get; set; }
        public int TotalPingvinpoeng { get; set; }
        public DateTime CreatedAt { get; set; }

        public List<HistorySummary> HistoryRecords { get; set; } = new();
    }

    /// <summary>
    /// Summary of a single history record (group membership).
    /// </summary>
    public class HistorySummary
    {
        public int Id { get; set; }
        public string GroupName { get; set; }
        public string? RoleName { get; set; }
        public string Semester { get; set; }
        public bool ContractSigned { get; set; }
        public int Pingvinpoeng { get; set; }
    }
}
