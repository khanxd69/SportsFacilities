using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-select name="Category" label="Customer Category" options="Model.CategoryOptions" />
// Renders a Bootstrap floating-label <select> from a list of SelectListItem.
[HtmlTargetElement("sf-select", TagStructure = TagStructure.WithoutEndTag)]
public class SelectTagHelper : TagHelper
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public IEnumerable<SelectListItem> Options { get; set; } = [];
    public string? SelectedValue { get; set; }
    public bool Required { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "form-floating mb-3");

        var requiredAttr = Required ? " required" : "";
        var optionsHtml = string.Join(string.Empty, Options.Select(option =>
        {
            var selectedAttr = option.Value == SelectedValue ? " selected" : "";
            return $"""<option value="{Encode(option.Value ?? string.Empty)}"{selectedAttr}>{Encode(option.Text)}</option>""";
        }));

        var html = $"""
            <select class="form-select" id="{Name}" name="{Name}"{requiredAttr}>
                {optionsHtml}
            </select>
            <label for="{Name}">{Encode(Label)}</label>
            """;

        output.Content.SetHtmlContent(html);
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
