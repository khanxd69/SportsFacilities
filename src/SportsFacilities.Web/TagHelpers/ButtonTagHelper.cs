using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-button variant="primary" size="lg" href="/somewhere">Save</sf-button>
// Renders a Bootstrap-styled <button> or, if href is set, an <a> styled as a button.
[HtmlTargetElement("sf-button")]
public class ButtonTagHelper : TagHelper
{
    public string Variant { get; set; } = "primary";
    public string? Size { get; set; }
    public string Type { get; set; } = "button";
    public string? Href { get; set; }
    public bool Disabled { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var isLink = !string.IsNullOrEmpty(Href);
        output.TagName = isLink ? "a" : "button";
        output.TagMode = TagMode.StartTagAndEndTag;

        var cssClass = $"btn btn-{Variant}";
        if (!string.IsNullOrEmpty(Size))
        {
            cssClass += $" btn-{Size}";
        }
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
}
