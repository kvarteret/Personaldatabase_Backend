using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.Tasks;
using KvarteretBackend.Application.Services.Identity;

namespace KvarteretBackend.Application.Services.Identity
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
        Task<JwtSecurityToken> CreateAccessToken(ApplicationUser user);
        Task<JwtSecurityToken> CreateRefreshToken(ApplicationUser user);
        bool ValidateRefreshToken(string refreshToken);
    }
}