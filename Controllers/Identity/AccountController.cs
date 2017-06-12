using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using IdentityServer4.Services;
using IdentityServer4.Stores;
using KvarteretBackend.Constants;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Models.Json;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class AccountController : IdentityController
    {
        private readonly UserDbContext _context;
        private readonly DbSet<User> _dbSet;
        private readonly IUserService _userService;
        private readonly Tokens _tokens;

        public AccountController(
            UserDbContext context,
            IUserService userService,
            IOptions<Tokens> options,
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IEmailSender emailSender,
            ISmsSender smsSender,
            ILoggerFactory loggerFactory) : base(userManager, signInManager, emailSender, smsSender, loggerFactory)
        {
            this._context = context;
            this._dbSet = context.Users;
            this._userService = userService;
            this._tokens = options.Value;
        }

        [HttpPost]
        [ValidateModel]
        [AllowAnonymous]
        public async Task<IActionResult> CreateToken([FromBody] LoginModel model)
        {
            Console.WriteLine(JsonConvert.SerializeObject(model));
            try
            {
                var user = await _userService.GetUserByUsername(model.Username);
                if (user != null)
                {
                    if (_userService.VerifyHashedPassword(user, model.Password) == PasswordVerificationResult.Success)
                    {
                        var userClaims = await _userService.GetClaims(user);

                        var claims = new[]
                        {
                            new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
                            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                            new Claim(JwtRegisteredClaimNames.Email, user.Email)
                        }.Union(userClaims);

                        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokens.Key));
                        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                        var token = new JwtSecurityToken(
                            issuer: _tokens.Issuer,
                            audience: _tokens.Audience,
                            claims: claims,
                            expires: DateTime.Now.AddMinutes(15),
                            signingCredentials: creds
                            );

                        return Ok(new
                        {
                            token = new JwtSecurityTokenHandler().WriteToken(token),
                            expiration = token.ValidTo
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
            }

            return BadRequest("Failed to login");
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<RegisterModel>(json);

            if (ModelState.IsValid)
            {
                var user = new User { UserName = model.Username, Name = model.Name, Email = model.Email };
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
                    var createdUser = GetCurrentUserAsync();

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

            // If we got this far, something failed, redisplay form
            return BadRequest();
        }

        [HttpPost]
        public async Task<IActionResult> Login([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<LoginModel>(json);

            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, model.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    _logger.LogInformation(1, "User logged in.");

                    // Update the time of the last login
                    var user = await _userManager.FindByNameAsync(model.Username);
                    user.LastLogin = DateTime.Now;
                    _dbSet.Update(user);
                    _context.SaveChanges();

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
                    var user = await GetCurrentUserAsync();
                    return Forbid("User account has been locket out. Lockout ends: " + user.LockoutEnd);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    return BadRequest("Invalid login attempt. Have you verified your email?");
                }
            }

            // If we got this far, something failed, redisplay form
            return BadRequest();
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation(4, "User logged out.");
            return Ok();
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string userId, string code)
        {
            if (userId == null || code == null)
            {
                return BadRequest("Error with inputs.");
            }
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }
            var result = await _userManager.ConfirmEmailAsync(user, code);
            if (result.Succeeded)
            {
                return Ok();
            }
            else
            {
                return BadRequest("Wrong code provided.");
            }

        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel model)
        {
            var user = await _userManager.FindByNameAsync(model.Username);

            if (ModelState.IsValid)
            {
                if (user == null || !(await _userManager.IsEmailConfirmedAsync(user)))
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    return NotFound();
                }

                // For more information on how to enable account confirmation and password reset please visit https://go.microsoft.com/fwlink/?LinkID=532713
                // Send an email with this link
                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                var callbackUrl = Url.Action(nameof(ResetPasswordConfirmation), "Account", new { userId = user.Id, code = code }, protocol: HttpContext.Request.Scheme);
                await _emailSender.SendEmailAsync(user.Email, "Reset Password",
                    $"Please reset your password by clicking here: <a href='{callbackUrl}'>link</a>");
                return Ok();
            }

            // If we got this far, something failed
            return BadRequest();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPasswordConfirmation()
        {
            // TODO Return a simple verification view
            return Ok();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<ResetPasswordModel>(json);

            if (!ModelState.IsValid)
            {
                return BadRequest();
            }
            var user = await _userManager.FindByEmailAsync(model.Email);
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
        [AllowAnonymous]
        public async Task<IActionResult> SendCode([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<SendCodeModel>(json);

            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                return NotFound();
            }

            // Generate the token and send it
            var code = await _userManager.GenerateTwoFactorTokenAsync(user, model.SelectedProvider);
            if (string.IsNullOrWhiteSpace(code)) { }

            var message = "Your security code is: " + code;
            if (model.SelectedProvider == "Email")
            {
                await _emailSender.SendEmailAsync(await _userManager.GetEmailAsync(user), "Security Code", message);
            }
            else if (model.SelectedProvider == "Phone")
            {
                await _smsSender.SendSmsAsync(await _userManager.GetPhoneNumberAsync(user), message);
            }

            return Ok();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyCode([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<VerifyCodeModel>(json);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // The following code protects for brute force attacks against the two factor codes.
            // If a user enters incorrect codes for a specified amount of time then the user account
            // will be locked out for a specified amount of time.
            var result = await _signInManager.TwoFactorSignInAsync(model.Provider, model.Code, model.RememberMe, model.RememberBrowser);
            if (result.Succeeded)
            {
                return Ok();
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning(7, "User account locked out.");
                return Forbid("Lockout");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid code.");
                return BadRequest(model);
            }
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
        public IActionResult Remove(int id)
        {
            var entity = _dbSet.Find(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(400, UnknownError);
            
            return Ok();
        }
    }
}