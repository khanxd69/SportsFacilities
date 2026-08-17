using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-icon name="dashboard" />
// Small hand-authored inline-SVG icon set for the app-shell sidebars (Ops Console design
// system — Dev-Docs/design-system-v2.md), so nav icons don't require a new font/CDN
// dependency. Unknown names render nothing rather than throwing, since a missing icon
// shouldn't take a nav item down with it.
[HtmlTargetElement("sf-icon")]
public class IconTagHelper : TagHelper
{
    public string Name { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "app-icon");
        output.Attributes.SetAttribute("viewBox", "0 0 24 24");
        output.Attributes.SetAttribute("fill", "none");
        output.Attributes.SetAttribute("stroke", "currentColor");
        output.Attributes.SetAttribute("stroke-width", "1.8");
        output.Attributes.SetAttribute("stroke-linecap", "round");
        output.Attributes.SetAttribute("stroke-linejoin", "round");
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Content.SetHtmlContent(PathFor(Name));
    }

    private static string PathFor(string name) => name switch
    {
        "home" => """<path d="M4 11.5 12 4l8 7.5"/><path d="M6 10v9a1 1 0 0 0 1 1h3v-6h4v6h3a1 1 0 0 0 1-1v-9"/>""",
        "dashboard" => """<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>""",
        "building" => """<rect x="5" y="3" width="14" height="18" rx="1.5"/><path d="M9 8h1M14 8h1M9 12h1M14 12h1M9 16h1M14 16h1"/>""",
        "users" => """<circle cx="9" cy="8" r="3"/><path d="M3.5 20a5.5 5.5 0 0 1 11 0"/><circle cx="17" cy="9" r="2.4"/><path d="M15.5 13.2a4.5 4.5 0 0 1 5.7 4.3"/>""",
        "clipboard" => """<rect x="6" y="4.5" width="12" height="16" rx="1.5"/><rect x="9" y="3" width="6" height="3" rx="1"/><path d="M9 11h6M9 14.5h6M9 18h4"/>""",
        "badge" => """<rect x="3.5" y="6" width="17" height="12" rx="2"/><circle cx="8.5" cy="12" r="2"/><path d="M13 10.5h5M13 13.5h5"/>""",
        "calendar" => """<rect x="4" y="5.5" width="16" height="14.5" rx="1.5"/><path d="M4 10h16M8 3.5v3M16 3.5v3"/>""",
        "shield" => """<path d="M12 3.5 19 6.5v5c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9v-5Z"/>""",
        "user-check" => """<circle cx="9" cy="8" r="3.2"/><path d="M3.5 20a5.5 5.5 0 0 1 11 0"/><path d="m16 13 2 2 3-3.5"/>""",
        "clock" => """<circle cx="12" cy="12" r="8"/><path d="M12 7.5V12l3 2"/>""",
        "bar-chart" => """<path d="M5 20V11M11 20V6M17 20v-7"/><path d="M4 20h16"/>""",
        "file-text" => """<path d="M7 3.5h7l4 4V20a1 1 0 0 1-1 1H7a1 1 0 0 1-1-1V4.5a1 1 0 0 1 1-1Z"/><path d="M14 3.5V8h4"/><path d="M9 12.5h6M9 15.5h6M9 18h3.5"/>""",
        "user-circle" => """<circle cx="12" cy="12" r="8.5"/><circle cx="12" cy="10" r="2.6"/><path d="M6.7 18.2a5.6 5.6 0 0 1 10.6 0"/>""",
        "user-plus" => """<circle cx="8.5" cy="8.5" r="3.2"/><path d="M3 20a5.5 5.5 0 0 1 11 0"/><path d="M18 8v6M15 11h6"/>""",
        "list" => """<path d="M8 6.5h12M8 12h12M8 17.5h12"/><circle cx="4" cy="6.5" r="1"/><circle cx="4" cy="12" r="1"/><circle cx="4" cy="17.5" r="1"/>""",
        "cash" => """<rect x="3" y="7" width="18" height="11" rx="1.6"/><circle cx="12" cy="12.5" r="2.6"/><path d="M6.5 7v-.5A1.5 1.5 0 0 1 8 5h8a1.5 1.5 0 0 1 1.5 1.5V7"/>""",
        "search" => """<circle cx="10.5" cy="10.5" r="6"/><path d="m15 15 5 5"/>""",
        _ => string.Empty
    };
}
