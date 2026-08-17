using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SportsFacilities.Web.Filters;

// Bug fix: MustChangePassword used to only be checked once, at the AdminLogin redirect —
// nothing stopped a signed-in admin who still owed a password change from navigating straight
// to /Chief, /SoSports, etc. afterward. This runs on every MVC action and bounces any admin
// whose auth cookie carries MustChangePassword=true (AccountController.SignInAdminAsync sets
// it) back to ChangePassword, until they actually change it — the one narrow exception being
// ChangePassword/Logout themselves, which must stay reachable.
//
// Registered globally in Program.cs (MvcOptions.Filters), not per-controller, so it can't be
// forgotten on a new admin controller the way a per-class attribute could be.
public class RequirePasswordChangeFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var mustChangePassword = user.HasClaim("AccountType", "Admin")
            && user.HasClaim(c => c.Type == "MustChangePassword" && c.Value == bool.TrueString);

        if (mustChangePassword)
        {
            var controller = context.RouteData.Values["controller"]?.ToString();
            var action = context.RouteData.Values["action"]?.ToString();
            var isAllowedWhilePending = controller == "Account" && action is "ChangePassword" or "Logout";

            if (!isAllowedWhilePending)
            {
                context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
                return;
            }
        }

        await next();
    }
}
