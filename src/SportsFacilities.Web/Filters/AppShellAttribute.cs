using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SportsFacilities.Web.Filters;

// Applied to every controller whose views render inside _AdminLayout/_CustomerLayout, so the
// six shared Tag Helpers (sf-button, sf-card, sf-input, sf-select, sf-modal, sf-status-badge)
// render their Ops Console classes (Dev-Docs/design-system-v2.md) instead of the frozen
// public/landing Bootstrap ones.
//
// Has to be set here (a result filter, running before the view executes) rather than in the
// layout .cshtml itself: a child view's own Razor code — including its Tag Helpers — runs to
// completion before the Layout page's code block ever runs, so ViewData set inside
// _AdminLayout/_CustomerLayout arrives too late for the child view that consumes it. Same
// reason ViewData["AdminRole"] is already set from the controller, not the layout.
public class AppShellAttribute : ActionFilterAttribute
{
    public override void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ViewResult viewResult)
        {
            viewResult.ViewData["AppShell"] = true;
        }
        base.OnResultExecuting(context);
    }
}
