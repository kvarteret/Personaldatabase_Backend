using System;
using System.Threading.Tasks;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Models.JsonModels;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class RoleController : IdentityController
    {
        private readonly RoleManager<Role> _roleManager;

        public RoleController(
            RoleManager<Role> roleManager,
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IEmailSender emailSender,
            ISmsSender smsSender,
            ILoggerFactory loggerFactory) : base(userManager, signInManager, emailSender, smsSender, loggerFactory)
        {
            this._roleManager = roleManager;
        }

        [HttpPost]
        [Authorize(Policy = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<AddRoleModel>(json);
            
            if (ModelState.IsValid)
            {
                var role = new Role();
                role.Name = model.Name;
                IdentityResult result = await _roleManager.CreateAsync(role);
                if (result.Succeeded)
                {
                    return Ok();
                }
            }
            return BadRequest();
        }

        [HttpGet]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CurrentUserRole()
        {
            var user = await GetCurrentUserAsync();

            return Ok(user);
        }

        [HttpPost]
        //[ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUserToRole([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<AddUserToRoleModel>(json);

            if (ModelState.IsValid)
            {
                User user = null;
                if (model.UserId != null)
                {
                    user = await _userManager.FindByIdAsync(model.UserId.ToString());
                }
                else if (model.Username != null)
                {
                    user = await _userManager.FindByNameAsync(model.Username);
                }
                else
                {
                    return BadRequest(ErrorsInJSONInput);
                }
                var role = await _roleManager.FindByNameAsync(model.RoleName);
                var result = await _userManager.AddToRoleAsync(user, role.Name);
                if (result.Succeeded)
                {
                    return Ok();
                }
            }
            return BadRequest();
        }
    }
}