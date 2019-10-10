using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Http.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace KvarteretBackend.Services
{
    public class UserService : IUserService
    {
        private UserManager<ApplicationUser> _userManager;
        private SignInManager<ApplicationUser> _signInManager;
        private IPasswordHasher<ApplicationUser> _passwordHasher;
        private Tokens _tokens;

        public UserService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IPasswordHasher<ApplicationUser> hasher, IOptions<Tokens> options)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _passwordHasher = hasher;
            _tokens = options.Value;
        }

        public async Task<ApplicationUser> GetUserByUsername(string username)
        {
            return await _userManager.FindByNameAsync(username);
        }

        public async Task<IdentityResult> CreateUser(ApplicationUser user, string password)
        {
            return await _userManager.CreateAsync(user, password);
        }

        public async Task<SignInResult> SignIn(string username, string password)
        {
            return await _signInManager.PasswordSignInAsync(username, password, false, false);
        }

        public async Task SignOut()
        {
            await _signInManager.SignOutAsync();
        }

        public PasswordVerificationResult VerifyHashedPassword(ApplicationUser user, string password)
        {
            return _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        }

        public async Task<IList<Claim>> GetClaims(ApplicationUser user)
        {
            return await _userManager.GetClaimsAsync(user);
        }

        public async Task<string> GetRoleName(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault();
            return role != null ? role : AuthConstants.Tilskuer;
        }

        public Microsoft.AspNetCore.Authentication.AuthenticationProperties ConfigureExternalAuthenticationProperties(string provider, string redirectUrl)
        {
            var authenticationProperties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return authenticationProperties;
        }

        public async Task<JwtSecurityToken> CreateAccessToken(ApplicationUser user)
        {
            var userClaims = await GetClaims(user);

            var role = await GetRoleName(user);

            var accessClaims = new[] {
                new Claim (JwtRegisteredClaimNames.Sub, user.UserName),
                    new Claim (JwtRegisteredClaimNames.Jti, Guid.NewGuid ().ToString ()),
                    new Claim (JwtRegisteredClaimNames.Email, user.Email),
                    new Claim ("http://schemas.microsoft.com/ws/2008/06/identity/claims/role", role)
            }.Union(userClaims);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokens.Key));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var accessToken = new JwtSecurityToken(
                issuer: _tokens.Issuer,
                audience: _tokens.Audience,
                claims: accessClaims,
                expires: DateTime.Now.AddMinutes(_tokens.AccessExpiration),
                signingCredentials: creds
            );

            return accessToken;
        }

        public async Task<JwtSecurityToken> CreateRefreshToken(ApplicationUser user)
        {
            var userClaims = await GetClaims(user);

            var accessClaims = new[] {
                new Claim (JwtRegisteredClaimNames.Sub, user.UserName),
                    new Claim (JwtRegisteredClaimNames.Jti, Guid.NewGuid ().ToString ())
            }.Union(userClaims);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokens.Key));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var refreshToken = new JwtSecurityToken(
                issuer: _tokens.Issuer,
                audience: _tokens.Audience,
                claims: accessClaims,
                expires: DateTime.Now.AddMinutes(_tokens.RefreshExpiration),
                signingCredentials: creds
            );

            return refreshToken;
        }

        public bool ValidateRefreshToken(string refreshToken)
        {
            SecurityToken validatedToken;
            var validationParams = new TokenValidationParameters()
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokens.Key)),
                NameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier",
                ValidIssuer = _tokens.Issuer,
                ValidAudience = _tokens.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
            try
            {
                new JwtSecurityTokenHandler().ValidateToken(refreshToken, validationParams, out validatedToken);
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                return false;
            }
        }

        AuthenticationProperties IUserService.ConfigureExternalAuthenticationProperties(string provider, string redirectUrl)
        {
            throw new NotImplementedException();
        }
    }
}