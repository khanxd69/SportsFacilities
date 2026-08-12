using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-card title="Badminton" subtitle="Gymnasium Facility">
//   Any Razor content here becomes the card body.
// </sf-card>
[HtmlTargetElement("sf-card")]
public class CardTagHelper : TagHelper
{
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string? ImageUrl { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var childContent = await output.GetChildContentAsync();

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        var existingClass = output.Attributes["class"]?.Value?.ToString();
        output.Attributes.SetAttribute("class", string.IsNullOrEmpty(existingClass) ? "card" : $"card {existingClass}");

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
        html += $"""<div class="card-text">{childContent.GetContent()}</div>""";
        html += "</div>";

        output.Content.SetHtmlContent(html);
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
