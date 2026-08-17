using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-modal id="rejectApplicationModal" title="Reject Application" trigger-text="Reject"
//           trigger-variant="danger" confirm-text="Reject Application" confirm-variant="danger"
//           form-action="/Chief/Applications/Reject">
//   Body content (e.g. a reason textarea) goes here.
// </sf-modal>
// Renders both the trigger button and the Bootstrap modal markup. The modal's structural
// classes (.modal/.modal-dialog/.modal-content/...) are Bootstrap's own — they drive
// bootstrap.Modal's JS and base positioning CSS, so they're never swapped out. Only the
// trigger/confirm/cancel *buttons* pick up the app-shell's Ops Console styling
// (Dev-Docs/design-system-v2.md) when ViewData["AppShell"] is set.
//
// FormAction builds a plain HTML <form> (not Razor's <form> tag helper, since this is a raw
// string), so — unlike asp-action forms — it never got an anti-forgery token automatically.
// That went unnoticed until SoSportsController.ToggleFacilityActive became the first
// [ValidateAntiForgeryToken] action actually driven through sf-modal's form-action, and it
// 400'd. Fixed by minting the token here via IAntiforgery, same as the framework's own helper.
[HtmlTargetElement("sf-modal")]
public class ModalTagHelper(IAntiforgery antiforgery) : TagHelper
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TriggerText { get; set; } = "Open";
    public string TriggerVariant { get; set; } = "primary";
    public string ConfirmText { get; set; } = "Confirm";
    public string ConfirmVariant { get; set; } = "primary";
    public string CancelText { get; set; } = "Cancel";
    public string? FormAction { get; set; }

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var childContent = await output.GetChildContentAsync();
        var isAppShell = ViewContext?.ViewData["AppShell"] is true;

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;

        var confirmButton = $"""<button type="{(FormAction is null ? "button" : "submit")}" class="{ButtonClass(ConfirmVariant, isAppShell)}">{Encode(ConfirmText)}</button>""";
        var cancelButton = $"""<button type="button" class="{ButtonClass("secondary", isAppShell)}" data-bs-dismiss="modal">{Encode(CancelText)}</button>""";
        var triggerButton = $"""<button type="button" class="{ButtonClass(TriggerVariant, isAppShell)}" data-bs-toggle="modal" data-bs-target="#{Id}">{Encode(TriggerText)}</button>""";

        var modalInner = $"""
            <div class="modal-header">
              <h1 class="modal-title fs-5" id="{Id}Label">{Encode(Title)}</h1>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
            </div>
            <div class="modal-body">
              {childContent.GetContent()}
            </div>
            <div class="modal-footer">
              {cancelButton}
              {confirmButton}
            </div>
            """;

        var modalContent = FormAction is null
            ? modalInner
            : $"""<form method="post" action="{Encode(FormAction)}">{AntiForgeryTokenInput()}{modalInner}</form>""";

        var html = $"""
            {triggerButton}
            <div class="modal fade" id="{Id}" tabindex="-1" aria-labelledby="{Id}Label" aria-hidden="true">
              <div class="modal-dialog">
                <div class="modal-content">
                  {modalContent}
                </div>
              </div>
            </div>
            """;

        output.Content.SetHtmlContent(html);
    }

    private static string ButtonClass(string variant, bool isAppShell) =>
        isAppShell ? $"app-btn {ButtonTagHelper.AppVariantClass(variant)}" : $"btn btn-{variant}";

    private string AntiForgeryTokenInput()
    {
        var tokens = antiforgery.GetAndStoreTokens(ViewContext.HttpContext);
        return $"""<input type="hidden" name="{tokens.FormFieldName}" value="{Encode(tokens.RequestToken!)}" />""";
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
