using System;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Application.DTOs.Personal
{
    /// <summary>
    /// Request to update an existing person.
    /// </summary>
    public class UpdatePersonalRequest
    {
        [Required]
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Gender is required")]
        public string Gender { get; set; }

        [Phone(ErrorMessage = "Invalid phone number format")]
        public string? Phone { get; set; }

        public DateTime? BirthDate { get; set; }

        public string? StreetAddress { get; set; }

        public string? PostalCode { get; set; }
    }
}
