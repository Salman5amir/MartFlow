using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SuperShopManagement.Security
{
    // Usage: [HasPermission("Products.View")] on a controller or action
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class HasPermissionAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string _code;
        public HasPermissionAttribute(string code) => _code = code;

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;

            if (user.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();   // go to login
                return;
            }

            // Admin always passes; others need the permission claim
            if (user.IsInRole("Admin") || user.HasClaim("Permission", _code))
                return;

            context.Result = new ForbidResult();          // goes to Access Denied
        }
    }
}