using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KvarteretBackend.Models.Json
{
    public class AccountOutputModel
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public AccountStatus Status { get; set; }

        public AccountOutputModel(int id, string username, string name, string email, string role) 
        {
            this.Id = id;
            this.Username = username;
            this.Name = name;
            this.Email = email;
            this.Status = RoleNameToAccountStatus(role);
        }

        public enum AccountStatus
        {
            ADMIN,
            GRUPPEADMIN,
            TILSKUER
        }

        private AccountStatus RoleNameToAccountStatus(string role)
        {
            switch (role)
            {
                case "Admin":
                    return AccountStatus.ADMIN;
                case "Gruppeadmin":
                    return AccountStatus.GRUPPEADMIN;
                default: 
                    return AccountStatus.TILSKUER;
            }
        }
    }

    public class AccountUpdateModel
    {
        [Required]
        public int Id { get; set; }
        
        public string Name { get; set; }
        
        [EmailAddress] 
        public string Email { get; set; }

        public User UpdateEntityFromModel(User entity)
        {
            if (Name != null) entity.Name = Name;
            if (Email != null) entity.Email = Email;
            return entity;
        }
    }

    public class RegisterModel
    {
        [Required]
        public string Username { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required] 
        [EmailAddress] 
        public string Email { get; set; }
    }

    public class LoginModel
    {
        [Required] 
        public string Username { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
    }

    public class ChangePasswordModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string OldPassword { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }
    }

    public class ForgotPasswordModel
    {
        [Required] 
        public string Username { get; set; }
    }

    public class ResetPasswordModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }

        public string Code { get; set; }
    }

    public class SendCodeModel
    {
        public string SelectedProvider { get; set; }

        public ICollection<SelectListItem> Providers { get; set; }
    }

    public class VerifyCodeModel
    {
        [Required]
        public string Provider { get; set; }

        [Required]
        public string Code { get; set; }

        public bool RememberBrowser { get; set; }
        
        public bool RememberMe { get; set; }
    }
}