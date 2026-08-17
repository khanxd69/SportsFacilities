using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-input name="Email" label="Email Address" type="email" required="true" />
// Renders a Bootstrap floating-label input on the frozen public/landing layout, or the
// app-shell's label-above field (Dev-Docs/design-system-v2.md) when ViewData["AppShell"] is
// set by _AdminLayout/_CustomerLayout. Kept to plain attributes (no asp-for model binding
// magic) so it stays easy to read for a team new to Razor component patterns.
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

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        var hasError = !string.IsNullOrEmpty(ErrorMessage);
        var requiredAttr = Required ? " required" : "";
        var valueAttr = Value is null ? "" : $" value=\"{Encode(Value)}\"";
        var label = Encode(Label);
        var isAppShell = ViewContext?.ViewData["AppShell"] is true;

        output.Attributes.SetAttribute("class", isAppShell ? "app-field" : "form-floating mb-3");
        output.Content.SetHtmlContent(isAppShell
            ? BuildAppShellHtml(hasError, requiredAttr, valueAttr, label)
            : BuildBootstrapHtml(hasError, requiredAttr, valueAttr, label));
    }

    private string BuildBootstrapHtml(bool hasError, string requiredAttr, string valueAttr, string label)
    {
        var inputClass = hasError ? "form-control is-invalid" : "form-control";
        if (IsPassword)
        {
            inputClass += " has-password-toggle";
        }

        // No extra wrapper div here on purpose: Bootstrap's floating-label CSS
        // (.form-floating > .form-control:focus ~ label) requires the input and label to be
        // direct children of .form-floating, which is already position:relative in Bootstrap —
        // the toggle button can just be a third direct child, absolutely positioned against it.
        var html = $"""
            <input type="{Type}" class="{inputClass}" id="{Name}" name="{Name}" placeholder="{label}"{valueAttr}{requiredAttr} />
            <label for="{Name}">{label}</label>
            {PasswordToggleButtonOrEmpty()}
            """;

        if (hasError)
        {
            html += $"""<div class="invalid-feedback">{Encode(ErrorMessage!)}</div>""";
        }
        else if (!string.IsNullOrEmpty(HelpText))
        {
            html += $"""<div class="form-text">{Encode(HelpText)}</div>""";
        }

        return html;
    }

    private string BuildAppShellHtml(bool hasError, string requiredAttr, string valueAttr, string label)
    {
        var inputClass = hasError ? "app-input is-invalid" : "app-input";
        if (IsPassword)
        {
            inputClass += " has-password-toggle";
        }
        var requiredMark = Required ? """<span class="app-required">*</span>""" : "";

        var html = $"""
            <label class="app-label" for="{Name}">{label}{requiredMark}</label>
            <div class="password-field-wrap">
            <input type="{Type}" class="{inputClass}" id="{Name}" name="{Name}" placeholder="{label}"{valueAttr}{requiredAttr} />
            {PasswordToggleButtonOrEmpty()}
            </div>
            """;

        if (hasError)
        {
            html += $"""<div class="app-error">{Encode(ErrorMessage!)}</div>""";
        }
        else if (!string.IsNullOrEmpty(HelpText))
        {
            html += $"""<div class="app-help">{Encode(HelpText)}</div>""";
        }

        return html;
    }

    private bool IsPassword => Type == "password";

    // Accessible show/hide toggle for password fields (site.js's initPasswordToggles wires the
    // click behavior — this only emits the markup). Wrapped so it renders identically whether
    // the field is otherwise a Bootstrap floating-label input or an app-shell field.
    private string PasswordToggleButtonOrEmpty()
    {
        if (!IsPassword)
        {
            return string.Empty;
        }

        return $"""
            <button type="button" class="password-toggle-btn" data-password-toggle="{Name}" aria-label="Show password" title="Show password">
              <svg class="icon-eye" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12S5.5 5 12 5s10 7 10 7-3.5 7-10 7S2 12 2 12Z"/><circle cx="12" cy="12" r="3"/></svg>
              <svg class="icon-eye-off" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12S5.5 5 12 5c1.6 0 3 .3 4.2.9M22 12s-3.5 7-10 7c-1.6 0-3-.3-4.2-.9"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/><path d="M4 4l16 16"/></svg>
            </button>
            """;
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
