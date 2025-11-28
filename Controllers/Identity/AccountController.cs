#nullable enable
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class AccountController : KvarteretController
    {
        private readonly KvarteretDbContext _context;
        private readonly DbSet<ApplicationUser> _dbSet;
        private readonly IUserService _userService;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailSender _emailSender;

        public AccountController(
            KvarteretDbContext context,
            IUserService userService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IAuthorizationService authService,
            IEmailSender emailSender,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _context = context;
            _dbSet = context.Users;
            _userService = userService;
            _signInManager = signInManager;
            _emailSender = emailSender;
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

            if (user == null) return BadRequest("Username does not exist.");
            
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

            return BadRequest("Username or password is wrong.");
        }

        [HttpPost]
        [ValidateModel]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (string.IsNullOrEmpty(model.Username))
            {
                model.Username = model.Email;
            }
            
            // Sjekk om e-post allerede finnes i Identity-databasen FØRST
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                // Sjekk om denne brukeren er koblet til Personal-databasen
                var linkedPersonal = await _context.personal
                    .FirstOrDefaultAsync(p => p.brukerkonto == existingUser.Id);
                
                // Sjekk om e-post finnes i Personal-databasen (selv om den ikke er koblet)
                var personalWithEmail = await _context.personal
                    .FirstOrDefaultAsync(p => p.epost == model.Email);
                
                string message = $"Denne e-posten er allerede registrert i systemet.";
                
                if (linkedPersonal != null)
                {
                    message += $" E-posten tilhører {linkedPersonal.GetFullName()}.";
                }
                else if (personalWithEmail != null)
                {
                    message += $" Det finnes informasjon om {personalWithEmail.GetFullName()} med denne e-posten.";
                }
                
                message += " Du kan logge inn med denne e-posten i stedet for å registrere deg på nytt.";
                
                return BadRequest(message);
            }
            
            // Sjekk om brukernavn allerede er i bruk
            var existingUsername = await _userManager.FindByNameAsync(model.Username);
            if (existingUsername != null)
            {
                return BadRequest($"Brukernavnet '{model.Username}' er allerede tatt. Velg et annet brukernavn.");
            }
            
            // Sjekk om e-post finnes i Personal-databasen og gjenbruk data hvis funnet
            var existingPersonal = await _context.personal
                .FirstOrDefaultAsync(p => p.epost == model.Email);
            
            string nameToUse;
            if (existingPersonal != null)
            {
                // Gjenbruk navn fra Personal-databasen
                nameToUse = existingPersonal.GetFullName();
                _logger.LogInformation("Found existing Personal record for email '{Email}', reusing name: '{Name}'", 
                    model.Email, nameToUse);
            }
            else
            {
                // Bruk oppgitt navn eller standard til e-post
                nameToUse = string.IsNullOrEmpty(model.Name) ? model.Email : model.Name;
            }

            var user = new ApplicationUser { UserName = model.Username, Name = nameToUse, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                // Koble Personal-record til den nye brukerkontoen hvis den finnes
                if (existingPersonal != null)
                {
                    existingPersonal.brukerkonto = user.Id;
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Linked Personal record (ID: {PersonalId}) to new user account (ID: {UserId})", 
                        existingPersonal.id, user.Id);
                }

                // Implement to enable email-verification
                // Send an email with this link 
                /*
                var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var callbackUrl = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, code = code }, protocol: HttpContext.Request.Scheme);
                await _emailSender.SendEmailAsync(model.Email, "Confirm your account",
                    "Please confirm your account by clicking this link: <a href=\"" + callbackUrl + "\">link</a>");
                */
                await _signInManager.SignInAsync(user, isPersistent: false);

                _logger.LogInformation(3, "User created a new account with password");
                var createdUser = await _userService.GetUserByUsername(user.UserName);
                await _userManager.AddToRoleAsync(createdUser, AuthConstants.Frivillig);
                createdUser = await _userService.GetUserByUsername(user.UserName);
                _logger.LogInformation("User registered: '{UserName}'", createdUser.UserName);
                return Ok();
            }

            // Håndter andre valideringsfeil med enkle, forståelige meldinger
            var errorString = "";
            var errors = result.Errors;
            foreach (var err in errors)
            {
                // Gi enkle, forståelige norske meldinger basert på feiltype
                string norskMelding = err.Code switch
                {
                    "DuplicateUserName" => "Brukernavnet er allerede tatt. Prøv et annet brukernavn.",
                    "DuplicateEmail" => "E-posten er allerede registrert. Prøv å logge inn i stedet.",
                    "PasswordTooShort" => "Passordet er for kort. Det må være minst 6 tegn langt.",
                    "PasswordRequiresDigit" => "Passordet må inneholde minst ett tall (0-9).",
                    "PasswordRequiresUpper" => "Passordet må inneholde minst én stor bokstav (A-Z).",
                    "PasswordRequiresLower" => "Passordet må inneholde minst én liten bokstav (a-z).",
                    "PasswordRequiresNonAlphanumeric" => "Passordet må inneholde minst ett spesialtegn (f.eks. !, @, #).",
                    _ => err.Description
                };
                
                errorString += norskMelding + " ";
            }
            
            ModelState.AddModelError(string.Empty, "Registrering feilet.");
            return BadRequest("Kunne ikke registrere deg.\n\n" + errorString.TrimEnd());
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
                _logger.LogInformation(1, "User logged in");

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
                _logger.LogWarning(2, "User account locked out");
                var user = await _userService.GetUserByUsername(model.Username);
                var lockoutEndLocal = user.LockoutEnd.Value.LocalDateTime.ToLocalTime();
                var returnMessage = "User account has been locked out. Lockout ends: " + lockoutEndLocal;
                return Forbidden(returnMessage);
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return BadRequest("Invalid login attempt. Have you verified your email?");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation(4, "User logged out");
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

            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                _logger.LogInformation(3, "User changed their password successfully");
                return Ok();
            }

            AddErrors(result);
            var errorString = "";
            foreach (var error in result.Errors)
            {
                errorString += error.Description + ". ";
            }
            return BadRequest(errorString.TrimEnd());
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
            var body = $"""
                       Click the link to reset password:
                       <br>
                       <br>
                       <a href='https://personal.kvarteret.no/#/reset-passord?username={user.UserName}&kode={code}' target='_blank'>https://personal.kvarteret.no/#/reset-passord?username={user.UserName}&kode={code}</a>
                       <br>
                       <br>
                       If the link does not work; copy the following code into the reset password form:
                       <br>
                       {code}
                       <br>
                       <br>
                       Note: this code is only valid for 24 hours.
                       <br>
                       <br>
                       Greetings From Kvarteret
                       """;
            await _emailSender.SendEmailAsync(user.Email, "Reset Personaldatabase Password", body);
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
            if (!await _dbSet.AnyAsync(u => u.Id == entity.Id)) return NotFound(EntityDoesNotExist);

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
        public async Task<ActionResult<AccountOutputModel>> Get(int id)
        {
            var user = await _dbSet.FindAsync(id);
            if (user == null)
            {
                return NotFound($"User with id: '{id}' does not exist.");
            }
            return Ok(new AccountOutputModel(
                user.Id,
                user.UserName,
                user.Name,
                user.Email,
                await _userService.GetRoleName(user)
            ));
        }

        [HttpGet]
        [Authorize]
        public async Task<List<AccountOutputModel>> GetAll()
        {
            var users = await _dbSet.ToListAsync();
            var outputList = new List<AccountOutputModel>();
            foreach (var user in users)
            {
                outputList.Add(new AccountOutputModel(
                    user.Id,
                    user.UserName,
                    user.Name,
                    user.Email,
                    await _userService.GetRoleName(user)
                ));
            }
            return outputList;
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int id)
        {
            var user = await _dbSet.FindAsync(id);

            // Check if user exists
            if (user == null) return NotFound(EntityDoesNotExist);

            // Remove user and check for failure
            var result = await _userManager.DeleteAsync(user);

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