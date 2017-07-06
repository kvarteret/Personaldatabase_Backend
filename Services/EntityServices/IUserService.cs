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
        Task<User> GetUserByUsername(string username);
        Task<IdentityResult> CreateUser(User user, string password);
        Task<SignInResult> SignIn(string username, string password);
        Task SignOut();
        PasswordVerificationResult VerifyHashedPassword(User user, string password);
        Task<IList<Claim>> GetClaims(User user);
        Task<string> GetRoleName(User user);
        AuthenticationProperties ConfigureExternalAuthenticationProperties(string provider, string redirectUrl);
        Task<JwtSecurityToken> CreateAccessToken(User user);
        Task<JwtSecurityToken> CreateRefreshToken(User user);
        bool ValidateRefreshToken(string refreshToken);
    }
}
