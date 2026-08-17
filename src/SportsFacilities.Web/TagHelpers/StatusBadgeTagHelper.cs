using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-status-badge status="Active" />
// Single shared badge for the Active/Pending/Expired/... vocabulary that recurs across
// Membership, Booking, and Application entities (Dev-Docs architecture-checkpoint.md §7).
// Renders a hard Bootstrap pill badge on the frozen public/landing layout, or the app-shell's
// soft-fill status chip (Dev-Docs/design-system-v2.md) when ViewData["AppShell"] is set —
// same semantic vocabulary either way, different visual treatment.
[HtmlTargetElement("sf-status-badge")]
public class StatusBadgeTagHelper : TagHelper
{
    public string Status { get; set; } = string.Empty;

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var semantic = SemanticFor(Status);
        var isAppShell = ViewContext?.ViewData["AppShell"] is true;

        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", isAppShell
            ? $"app-chip {AppChipClassFor(semantic)}"
            : $"badge {BootstrapClassFor(semantic)}");
        output.Content.SetContent(Status);
    }

    private static string SemanticFor(string status) => status.ToLowerInvariant() switch
    {
        "active" or "confirmed" or "verified" or "completed" or "checkedin" or "approved" or "present" => "success",
        "pending" or "submitted" or "paymentpending" or "underreview" or "bookingattempt" or "requirescorrection" => "warning",
        "expired" or "inactive" or "noshow" or "unavailable" or "notmarked" => "neutral",
        "graceperiod" => "info",
        "cancelled" or "rejected" or "paymentfailed" or "failed" or "absent" => "danger",
        "available" => "accent",
        _ => "plain"
    };

    private static string BootstrapClassFor(string semantic) => semantic switch
    {
        "success" => "text-bg-success",
        "warning" => "text-bg-warning",
        "neutral" => "text-bg-secondary",
        "info" => "text-bg-info",
        "danger" => "text-bg-danger",
        "accent" => "text-bg-primary",
        _ => "text-bg-light text-dark"
    };

    private static string AppChipClassFor(string semantic) => semantic switch
    {
        "success" => "app-chip-success",
        "warning" => "app-chip-warning",
        "neutral" => "app-chip-neutral",
        "info" => "app-chip-info",
        "danger" => "app-chip-danger",
        "accent" => "app-chip-accent",
        _ => "app-chip-neutral"
    };
}
