using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-card title="Badminton" subtitle="Gymnasium Facility">
//   Any Razor content here becomes the card body.
// </sf-card>
// Renders the app-shell "Ops Console" card (Dev-Docs/design-system-v2.md) when inside
// _AdminLayout/_CustomerLayout; otherwise the original Bootstrap card, used by the frozen
// landing/public pages.
[HtmlTargetElement("sf-card")]
public class CardTagHelper : TagHelper
{
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string? ImageUrl { get; set; }

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var childContent = await output.GetChildContentAsync();
        var isAppShell = ViewContext?.ViewData["AppShell"] is true;

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        var existingClass = output.Attributes["class"]?.Value?.ToString();
        var baseClass = isAppShell ? "app-card" : "card";
        output.Attributes.SetAttribute("class", string.IsNullOrEmpty(existingClass) ? baseClass : $"{baseClass} {existingClass}");

        var html = isAppShell ? BuildAppShellHtml(childContent.GetContent()) : BuildBootstrapHtml(childContent.GetContent());
        output.Content.SetHtmlContent(html);
    }

    private string BuildBootstrapHtml(string bodyContent)
    {
        var html = "";
        if (!string.IsNullOrEmpty(ImageUrl))
        {
            html += $"""<img src="{Encode(ImageUrl)}" class="card-img-top" alt="{Encode(Title ?? string.Empty)}" />""";
        }

        html += """<div class="card-body">""";
        if (!string.IsNullOrEmpty(Title))
        {
            html += $"""<h5 class="card-title">{Encode(Title)}</h5>""";
        }
        if (!string.IsNullOrEmpty(Subtitle))
        {
            html += $"""<h6 class="card-subtitle mb-2 text-body-secondary">{Encode(Subtitle)}</h6>""";
        }
        html += $"""<div class="card-text">{bodyContent}</div>""";
        html += "</div>";
        return html;
    }

    private string BuildAppShellHtml(string bodyContent)
    {
        var html = "";
        if (!string.IsNullOrEmpty(ImageUrl))
        {
            html += $"""<img src="{Encode(ImageUrl)}" class="app-card-img" alt="{Encode(Title ?? string.Empty)}" />""";
        }
        if (!string.IsNullOrEmpty(Title))
        {
            html += $"""<h3 class="app-card-title">{Encode(Title)}</h3>""";
        }
        if (!string.IsNullOrEmpty(Subtitle))
        {
            html += $"""<p class="app-card-subtitle">{Encode(Subtitle)}</p>""";
        }
        html += $"""<div class="app-card-body">{bodyContent}</div>""";
        return html;
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
