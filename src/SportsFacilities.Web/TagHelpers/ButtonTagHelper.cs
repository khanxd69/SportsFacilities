using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-button variant="primary" size="lg" href="/somewhere">Save</sf-button>
// Renders a Bootstrap-styled <button> or, if href is set, an <a> styled as a button — unless
// the page is inside the app-shell (ViewData["AppShell"], set by _AdminLayout/_CustomerLayout),
// in which case it renders the Ops Console button classes instead (Dev-Docs/design-system-v2.md).
// The public/landing layout never sets that flag, so its buttons are unaffected.
[HtmlTargetElement("sf-button")]
public class ButtonTagHelper : TagHelper
{
    public string Variant { get; set; } = "primary";
    public string? Size { get; set; }
    public string Type { get; set; } = "button";
    public string? Href { get; set; }
    public bool Disabled { get; set; }

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var isLink = !string.IsNullOrEmpty(Href);
        output.TagName = isLink ? "a" : "button";
        output.TagMode = TagMode.StartTagAndEndTag;

        var cssClass = IsAppShell
            ? BuildAppShellClass()
            : $"btn btn-{Variant}" + (string.IsNullOrEmpty(Size) ? "" : $" btn-{Size}");
        output.Attributes.SetAttribute("class", cssClass);

        if (isLink)
        {
            output.Attributes.SetAttribute("href", Href);
            output.Attributes.SetAttribute("role", "button");
            if (Disabled)
            {
                output.Attributes.SetAttribute("aria-disabled", "true");
                output.Attributes.SetAttribute("tabindex", "-1");
                output.Attributes.SetAttribute("class", cssClass + " disabled");
            }
        }
        else
        {
            output.Attributes.SetAttribute("type", Type);
            if (Disabled)
            {
                output.Attributes.SetAttribute("disabled", "disabled");
            }
        }
    }

    private bool IsAppShell => ViewContext?.ViewData["AppShell"] is true;

    private string BuildAppShellClass()
    {
        var cssClass = $"app-btn {AppVariantClass(Variant)}";
        if (!string.IsNullOrEmpty(Size))
        {
            cssClass += $" app-btn-{Size}";
        }
        return cssClass;
    }

    internal static string AppVariantClass(string variant) => variant switch
    {
        "primary" => "app-btn-primary",
        "outline-primary" or "outline-secondary" or "outline" => "app-btn-ghost",
        "danger" => "app-btn-danger",
        "success" => "app-btn-success",
        _ => "app-btn-secondary"
    };
}
