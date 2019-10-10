using Microsoft.AspNetCore.Http.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using KvarteretBackend.Models.Identity;
using System.IdentityModel.Tokens.Jwt;

namespace KvarteretBackend.Services
{
    public interface IUserService
    {
        Task<ApplicationUser> GetUserByUsername(string username);
        Task<IdentityResult> CreateUser(ApplicationUser user, string password);
        Task<SignInResult> SignIn(string username, string password);
        Task SignOut();
        PasswordVerificationResult VerifyHashedPassword(ApplicationUser user, string password);
        Task<IList<Claim>> GetClaims(ApplicationUser user);
        Task<string> GetRoleName(ApplicationUser user);
        AuthenticationProperties ConfigureExternalAuthenticationProperties(string provider, string redirectUrl);
        Task<JwtSecurityToken> CreateAccessToken(ApplicationUser user);
        Task<JwtSecurityToken> CreateRefreshToken(ApplicationUser user);
        bool ValidateRefreshToken(string refreshToken);
    }
}
