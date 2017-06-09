using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Threading.Tasks;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace KvarteretBackend.IdentityTesting
{
    public class User : IdentityUser<int>
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public override int Id { get; set; }

        public User() { }
    }

    public class Role : IdentityRole<int>
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public override int Id { get; set; }

        public Role() { }
    }

    public class UserDbContext : IdentityDbContext<User, Role, int>
    {
        public UserDbContext(DbContextOptions<UserDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Asp Net Identity Tables
            modelBuilder.Entity<User>().ToTable("user");
            modelBuilder.Entity<User>().Property(u => u.UserName).HasMaxLength(255);
            modelBuilder.Entity<User>().Property(u => u.Email).HasMaxLength(255);
            modelBuilder.Entity<Role>().ToTable("role");
        }
    }

    [Route("api/[controller]/[action]")]
    public class UserController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly ISmsSender _smsSender;
        private static bool _databaseChecked;
        private readonly ILogger _logger;

        public UserController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IEmailSender emailSender,
            ISmsSender smsSender,
            ILoggerFactory loggerFactory)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _smsSender = smsSender;
            _logger = loggerFactory.CreateLogger<UserController>();
        }

        [HttpPost]
        [AllowAnonymous]
        //[ValidateAntiForgeryToken]
        public async Task<IActionResult> Register([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<RegisterModel>(json);

            if (ModelState.IsValid)
            {
                var user = new User { UserName = model.Brukernavn, Email = model.Epost };
                var result = await _userManager.CreateAsync(user, model.Passord);
                if (result.Succeeded)
                {
                    // For more information on how to enable account confirmation and password reset please visit http://go.microsoft.com/fwlink/?LinkID=532713
                    // Send an email with this link
                    //var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    //var callbackUrl = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, code = code }, protocol: HttpContext.Request.Scheme);
                    //await _emailSender.SendEmailAsync(model.Email, "Confirm your account",
                    //    "Please confirm your account by clicking this link: <a href=\"" + callbackUrl + "\">link</a>");
                    await _signInManager.SignInAsync(user, isPersistent: false);

                    _logger.LogInformation(3, "User created a new account with password.");
                    var createdUser = await _userManager.FindByNameAsync(model.Brukernavn);
                    return Ok(createdUser.Id);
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
                    return StatusCode(400, "Registration failed.\nError: " + errorString.TrimEnd());
                }
            }

            // If we got this far, something failed, redisplay form
            return StatusCode(400);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<LoginModel>(json);

            if (ModelState.IsValid)
            {
                // This doesn't count login failures towards account lockout
                // To enable password failures to trigger account lockout, set lockoutOnFailure: true
                var result = await _signInManager.PasswordSignInAsync(model.Brukernavn, model.Passord, model.RememberMe, lockoutOnFailure: false);
                if (result.Succeeded)
                {
                    _logger.LogInformation(1, "User logged in.");
                    return Ok();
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
                    var user = await _userManager.FindByNameAsync(model.Brukernavn);
                    return Forbid("User account has been locket out. Lockout ends: " + user.LockoutEnd);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    return StatusCode(400, model);
                }
            }

            // If we got this far, something failed, redisplay form
            return NotFound();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogOut()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation(4, "User logged out.");
            return Ok();
        }
    }
}