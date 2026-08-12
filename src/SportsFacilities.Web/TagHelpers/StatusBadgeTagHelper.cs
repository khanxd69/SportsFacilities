using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-status-badge status="Active" />
// Single shared badge for the Active/Pending/Expired/... vocabulary that recurs across
// Membership, Booking, and Application entities (Dev-Docs architecture-checkpoint.md §7).
[HtmlTargetElement("sf-status-badge")]
public class StatusBadgeTagHelper : TagHelper
{
    public string Status { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", $"badge {BadgeClassFor(Status)}");
        output.Content.SetContent(Status);
    }

    private static string BadgeClassFor(string status) => status.ToLowerInvariant() switch
    {
        "active" or "confirmed" or "verified" or "completed" or "checkedin" or "approved" => "text-bg-success",
        "pending" or "submitted" or "paymentpending" or "underreview" or "bookingattempt" or "requirescorrection" => "text-bg-warning",
        "expired" or "inactive" or "noshow" or "unavailable" => "text-bg-secondary",
        "graceperiod" => "text-bg-info",
        "cancelled" or "rejected" or "paymentfailed" or "failed" => "text-bg-danger",
        "available" => "text-bg-primary",
        _ => "text-bg-light text-dark"
    };
}
