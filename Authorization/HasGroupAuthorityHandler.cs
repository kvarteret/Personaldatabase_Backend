using System;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Identity;

namespace KvarteretBackend.Authorization
{
    public class HasGroupAuthorityHandler : AuthorizationHandler<GruppeadminRequirement, Grupper_Admin_Kobling>
    {
        private readonly KvarteretDbContext _context;

        public HasGroupAuthorityHandler(KvarteretDbContext context)
        {
            this._context = context;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
                                                       GruppeadminRequirement requirement,
                                                       Grupper_Admin_Kobling resource)
        {
            if (context.User == null || resource == null)
            {
                return Task.CompletedTask;
            }

            if (context.User.IsInRole(AuthConstants.Admin))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            if (context.User.IsInRole(AuthConstants.Gruppeadmin))
            {
                var isAdminOfGroup = _context.Grupper_Admin_Kobling.Find(resource.id_user, resource.id_gruppe) != null;
                if (isAdminOfGroup)
                {
                    context.Succeed(requirement);
                    return Task.CompletedTask;
                }
            }

            return Task.CompletedTask;
        }
    }
}