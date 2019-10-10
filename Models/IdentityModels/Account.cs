using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using KvarteretBackend.Authorization;
using KvarteretBackend.Models.IdentityModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KvarteretBackend.Models.Identity
{
    public class ApplicationUser : IdentityUser<int>
    {
        [StringLength(256)]
        public string Name { get; set; }

        public DateTime LastLogin { get; set; }

        public DateTime Created { get; set; }

        public ApplicationUser() {
            this.LastLogin = DateTime.Now;
            this.Created = DateTime.Now;
        }
    }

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
        
        private AccountStatus RoleNameToAccountStatus(string role)
        {
            switch (role)
            {
                case AuthConstants.Admin:
                    return AccountStatus.ADMIN;
                case AuthConstants.Gruppeadmin:
                    return AccountStatus.GRUPPEADMIN;
                case AuthConstants.Frivillig:
                    return AccountStatus.FRIVILLIG;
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

        public ApplicationUser UpdateEntityFromModel(ApplicationUser entity)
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
        public string Username { get; set; }

        [EmailAddress]
        public string Email { get; set; }

        [DataType(DataType.Password)]
        public string Password { get; set; }

        public string RefreshToken { get; set; }

        public bool RememberMe { get; set; }
    }

    public class ChangePasswordModel
    {
        [Required]
        public string Username { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string OldPassword { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }
    }

    public class ForgotPasswordModel
    {
        [Required]
        public string Username { get; set; }
    }

    public class ResetPasswordModel
    {
        [Required]
        public string Username { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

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