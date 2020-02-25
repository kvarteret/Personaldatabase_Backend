using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Models.IdentityModels;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class AccountController : KvarteretController
    {
        private readonly DbSet<ApplicationUser> _dbSet;
        private readonly IUserService _userService;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly Tokens _tokens;

        public AccountController(
            KvarteretDbContext context,
            IUserService userService,
            IOptions<Tokens> options,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IAuthorizationService authService,
            IEmailSender emailSender,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            this._dbSet = context.Users;
            this._userService = userService;
            this._signInManager = signInManager;
            this._emailSender = emailSender;
            this._tokens = options.Value;
        }

        [HttpPost]
        [ValidateModel]
        [AllowAnonymous]
        public async Task<IActionResult> CreateToken([FromBody] LoginModel model)
        {
            ApplicationUser user;
            if (model.Username == null)
            {
                if (model.Email == null)
                {
                    return BadRequest("Either email or username has to be provided.");
                }
                user = await _userManager.FindByEmailAsync(model.Email);
                model.Username = user.UserName;
            }
            else
            {
                user = await _userService.GetUserByUsername(model.Username);
            }
            if (user != null)
            {
                var tokenHandler = new JwtSecurityTokenHandler();

                var accessToken = await _userService.CreateAccessToken(user);

                if (model.RefreshToken == null)
                {
                    if (_userService.VerifyHashedPassword(user, model.Password) == PasswordVerificationResult.Success)
                    {
                        var refreshToken = await _userService.CreateRefreshToken(user);
                        return Ok(new
                        {
                            access_token = tokenHandler.WriteToken(accessToken),
                            refresh_token = tokenHandler.WriteToken(refreshToken),
                            expiration = accessToken.ValidTo
                        });
                    }
                }
                else
                {
                    var validToken = _userService.ValidateRefreshToken(model.RefreshToken);

                    if (!validToken) return Unauthorized();

                    return Ok(new
                    {
                        access_token = tokenHandler.WriteToken(accessToken),
                        expiration = accessToken.ValidTo
                    });
                }
            }

            return BadRequest("Username or password is wrong.");
        }

        [HttpPost]
        [ValidateModel]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (model.Username == null || model.Username == "")
            {
                model.Username = model.Email;
            }
            if (model.Name == null || model.Name == "")
            {
                model.Name = model.Email;
            }

            var user = new ApplicationUser { UserName = model.Username, Name = model.Name, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                // Implement to enable email-verification
                // Send an email with this link 
                /*
                var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var callbackUrl = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, code = code }, protocol: HttpContext.Request.Scheme);
                await _emailSender.SendEmailAsync(model.Email, "Confirm your account",
                    "Please confirm your account by clicking this link: <a href=\"" + callbackUrl + "\">link</a>");
                */
                await _signInManager.SignInAsync(user, isPersistent: false);

                _logger.LogInformation(3, "User created a new account with password.");
                var createdUser = await _userService.GetUserByUsername(user.UserName);
                await _userManager.AddToRoleAsync(createdUser, AuthConstants.Frivillig);
                createdUser = await _userService.GetUserByUsername(user.UserName);
                return Ok();
            }
            else
            {
                var errorString = "";
                var errors = result.Errors;
                foreach (var err in errors)
                {
                    errorString += err.Description + " ";
                }
                ModelState.AddModelError(string.Empty, "Invalid register attempt.");
                return BadRequest("Registration failed.\nError: " + errorString.TrimEnd());
            }
        }

        [HttpPost]
        [ValidateModel]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            if (model.Username == null)
            {
                if (model.Email == null)
                {
                    return BadRequest("Either email or username has to be provided.");
                }
                var user = await _userManager.FindByEmailAsync(model.Email);
                model.Username = user.UserName;
            }
            var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                _logger.LogInformation(1, "User logged in.");

                // Update the time of the last login
                var user = await _userManager.FindByNameAsync(model.Username);
                user.LastLogin = DateTime.Now;
                await _userManager.UpdateAsync(user);

                return Ok(new AccountOutputModel(user.Id, user.UserName, user.Name, user.Email, await _userService.GetRoleName(user)));
            }
            /* Add and modify this to implement TwoFactor
            if (result.RequiresTwoFactor)
            {
                return RedirectToAction(nameof(SendCode), new { ReturnUrl = returnUrl, RememberMe = model.RememberMe });
            }
            */
            if (result.IsLockedOut)
            {
                _logger.LogWarning(2, "User account locked out.");
                var user = await _userService.GetUserByUsername(model.Username);
                var lockoutEndLocal = user.LockoutEnd.Value.LocalDateTime.ToLocalTime();
                var returnMessage = "User account has been locked out. Lockout ends: " + lockoutEndLocal;
                return Forbidden(returnMessage);
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return BadRequest("Invalid login attempt. Have you verified your email?");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation(4, "User logged out.");
            return Ok();
        }

        [HttpPost]
        [ValidateModel]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            var user = await _userManager.FindByNameAsync(model.Username);
            if (user == null)
            {
                return NotFound();
            }
            else
            {
                var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
                if (result.Succeeded)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    _logger.LogInformation(3, "User changed their password successfully.");
                    return Ok();
                }
                else
                {
                    AddErrors(result);
                    var errorString = "";
                    foreach (var error in result.Errors)
                    {
                        errorString += error.Description + ". ";
                    }
                    return BadRequest(errorString.TrimEnd());
                }
            }
        }

        [HttpPost]
        [ValidateModel]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel model)
        {
            var user = await _userManager.FindByNameAsync(model.Username);

            if (user == null) // || !(await _userManager.IsEmailConfirmedAsync(user))) ==> We are not using email confirmation
            {
                return NotFound();
            }

            // For more information on how to enable account confirmation and password reset please visit https://go.microsoft.com/fwlink/?LinkID=532713
            // Send an email with this link
            var code = await _userManager.GeneratePasswordResetTokenAsync(user);
            var message = "Press the link to reset password: https://personal.kvarteret.no/#/reset-passord?kode=" + code + 
                " \n If the link doesn't work, copy the following code: " +  "\n\n " + code;
            await _emailSender.SendEmailAsync(user.Email, "Reset Password", message);
            return Ok();
        }

        [HttpPost]
        [ValidateModel]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel model)
        {
            var user = await _userManager.FindByNameAsync(model.Username);
            if (user == null)
            {
                return NotFound();
            }
            var result = await _userManager.ResetPasswordAsync(user, model.Code, model.Password);
            if (result.Succeeded)
            {
                return Ok();
            }
            AddErrors(result);
            return BadRequest();
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Update([FromBody] AccountUpdateModel model)
        {
            var entity = await _userManager.FindByIdAsync(model.Id.ToString());

            // Check if entity exists
            if (_dbSet.Find(model.Id) == null) return NotFound(EntityDoesNotExist);

            // Update the entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            var result = await _userManager.UpdateAsync(entity);
            if (result.Succeeded)
            {
                await _userManager.UpdateNormalizedEmailAsync(entity);
                return Ok();
            }
            var errorString = "";
            foreach (var error in result.Errors)
            {
                errorString += error.Description + ". ";
            }

            return BadRequest(errorString.TrimEnd());
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<AccountOutputModel> Get(int id)
        {
            var entity = _dbSet.Find(id);
            return new AccountOutputModel(entity.Id, entity.UserName, entity.Name, entity.Email, await _userService.GetRoleName(entity));
        }

        [HttpGet]
        [Authorize]
        public async Task<List<AccountOutputModel>> GetAll()
        {
            var entities = _dbSet;
            var outputList = new List<AccountOutputModel>();
            foreach (var entity in entities)
            {
                outputList.Add(new AccountOutputModel(entity.Id, entity.UserName, entity.Name, entity.Email, await _userService.GetRoleName(entity)));
            }
            return outputList;
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = _dbSet.Find(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            var result = await _userManager.DeleteAsync(entity);

            if (result.Succeeded)
            {
                return Ok();
            }

            var errorString = "";
            foreach (var error in result.Errors)
            {
                errorString += error.Description + ". ";
            }

            return BadRequest(errorString.TrimEnd());
        }

    }
}