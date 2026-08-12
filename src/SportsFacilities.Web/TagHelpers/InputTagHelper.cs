using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-input name="Email" label="Email Address" type="email" required="true" />
// Renders a Bootstrap floating-label input. Kept to plain attributes (no asp-for model
// binding magic) so it stays easy to read for a team new to Razor component patterns.
[HtmlTargetElement("sf-input", TagStructure = TagStructure.WithoutEndTag)]
public class InputTagHelper : TagHelper
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Type { get; set; } = "text";
    public string? Value { get; set; }
    public bool Required { get; set; }
    public string? HelpText { get; set; }
    public string? ErrorMessage { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "form-floating mb-3");

        var hasError = !string.IsNullOrEmpty(ErrorMessage);
        var inputClass = hasError ? "form-control is-invalid" : "form-control";
        var requiredAttr = Required ? " required" : "";
        var valueAttr = Value is null ? "" : $" value=\"{Encode(Value)}\"";
        var label = Encode(Label);

        var html = $"""
            <input type="{Type}" class="{inputClass}" id="{Name}" name="{Name}" placeholder="{label}"{valueAttr}{requiredAttr} />
            <label for="{Name}">{label}</label>
            """;

        if (hasError)
        {
            html += $"""<div class="invalid-feedback">{Encode(ErrorMessage!)}</div>""";
        }
        else if (!string.IsNullOrEmpty(HelpText))
        {
            html += $"""<div class="form-text">{Encode(HelpText)}</div>""";
        }

        output.Content.SetHtmlContent(html);
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
