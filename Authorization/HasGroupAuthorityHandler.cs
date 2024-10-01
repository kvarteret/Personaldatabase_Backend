#nullable enable
using System;
using KvarteretBackend.Data;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;

namespace KvarteretBackend.Authorization
{
    public class HasGroupAuthorityHandler : AuthorizationHandler<GruppeadminRequirement>
    {
        private readonly KvarteretDbContext _context;

        public HasGroupAuthorityHandler(KvarteretDbContext context)
        {
            this._context = context;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
                                                       GruppeadminRequirement requirement)
        {
            if (context.User == null)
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
                var isAdminOfGroup = _context.grupper_admin_kobling.Find(requirement.userId, requirement.gruppeId) != null;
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