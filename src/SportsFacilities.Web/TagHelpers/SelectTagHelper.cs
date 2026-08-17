using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-select name="Category" label="Customer Category" options="Model.CategoryOptions" />
// Renders a Bootstrap floating-label <select> on the frozen public/landing layout, or the
// app-shell's label-above field (Dev-Docs/design-system-v2.md) when ViewData["AppShell"] is
// set by _AdminLayout/_CustomerLayout.
[HtmlTargetElement("sf-select", TagStructure = TagStructure.WithoutEndTag)]
public class SelectTagHelper : TagHelper
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public IEnumerable<SelectListItem> Options { get; set; } = [];
    public string? SelectedValue { get; set; }
    public bool Required { get; set; }

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        var isAppShell = ViewContext?.ViewData["AppShell"] is true;
        var requiredAttr = Required ? " required" : "";
        var selectClass = isAppShell ? "app-select" : "form-select";
        var optionsHtml = string.Join(string.Empty, Options.Select(option =>
        {
            var selectedAttr = option.Value == SelectedValue ? " selected" : "";
            return $"""<option value="{Encode(option.Value ?? string.Empty)}"{selectedAttr}>{Encode(option.Text)}</option>""";
        }));

        output.Attributes.SetAttribute("class", isAppShell ? "app-field" : "form-floating mb-3");

        var html = isAppShell
            ? $"""
                <label class="app-label" for="{Name}">{Encode(Label)}{(Required ? """<span class="app-required">*</span>""" : "")}</label>
                <select class="{selectClass}" id="{Name}" name="{Name}"{requiredAttr}>
                    {optionsHtml}
                </select>
                """
            : $"""
                <select class="{selectClass}" id="{Name}" name="{Name}"{requiredAttr}>
                    {optionsHtml}
                </select>
                <label for="{Name}">{Encode(Label)}</label>
                """;

        output.Content.SetHtmlContent(html);
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
