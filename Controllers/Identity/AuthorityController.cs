using System;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Identity;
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
    public class AuthorityController : IdentityController
    {
        private readonly KvarteretDbContext _kvarteretContext;
        private readonly RoleManager<Role> _roleManager;

        public AuthorityController(
            KvarteretDbContext kvarteretContext,
            RoleManager<Role> roleManager,
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IEmailSender emailSender,
            ISmsSender smsSender,
            ILoggerFactory loggerFactory) : base(userManager, signInManager, emailSender, smsSender, loggerFactory)
        {
            this._kvarteretContext = kvarteretContext;
            this._roleManager = roleManager;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Roles = AuthConstants.Admin)]
        public async Task<IActionResult> AddRole([FromBody] AddRoleModel model)
        {
            IdentityResult result = await _roleManager.CreateAsync(new Role { Name = model.Name});

            if (result.Succeeded)
            {
                return Ok();
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> AddUserToRole([FromBody] AddUserToRoleModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId.ToString());
            if (user == null)
            {
                return NotFound(EntityDoesNotExist);
            }
            var role = await _roleManager.FindByNameAsync(model.AccountStatusToRoleName());
            if (role == null)
            {
                return NotFound(EntityDoesNotExist);
            }
            var result = await _userManager.AddToRoleAsync(user, role.Name);
            if (result.Succeeded)
            {
                return Ok();
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Roles = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveUserFromRole([FromBody] AddUserToRoleModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId.ToString());
            if (user == null)
            {
                return NotFound(EntityDoesNotExist);
            }
            var role = await _roleManager.FindByNameAsync(model.AccountStatusToRoleName());
            if (role == null)
            {
                return NotFound(EntityDoesNotExist);
            }
            var result = await _userManager.RemoveFromRoleAsync(user, role.Name);
            if (result.Succeeded)
            {
                return Ok();
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Roles = AuthConstants.Admin)]
        public async Task<IActionResult> ChangeUserStatus([FromBody] ChangeUserRoleModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId.ToString());
            if (user == null)
            {
                return NotFound(EntityDoesNotExist);
            }
            string role = model.AccountStatusToRoleName();
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains(role))
            {
                return BadRequest("User already has this role.");
            }

            bool success = true;
            if (role == AuthConstants.Admin || role == AuthConstants.Gruppeadmin)
            {
                var added = await _userManager.AddToRoleAsync(user, role);
                success = added.Succeeded;
            }
            var result = await _userManager.RemoveFromRolesAsync(user, roles);
            if (result.Succeeded && success)
            {
                return Ok();
            }
            else
            {
                return BadRequest();
            }
        }
    }
}