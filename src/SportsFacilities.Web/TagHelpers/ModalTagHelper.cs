using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SportsFacilities.Web.TagHelpers;

// <sf-modal id="rejectApplicationModal" title="Reject Application" trigger-text="Reject"
//           trigger-variant="danger" confirm-text="Reject Application" confirm-variant="danger"
//           form-action="/Chief/Applications/Reject">
//   Body content (e.g. a reason textarea) goes here.
// </sf-modal>
// Renders both the trigger button and the Bootstrap modal markup. When form-action is set,
// the whole modal is wrapped in a <form> so Confirm submits it; otherwise Confirm is a plain
// button left for page-specific JavaScript to hook into later.
[HtmlTargetElement("sf-modal")]
public class ModalTagHelper : TagHelper
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TriggerText { get; set; } = "Open";
    public string TriggerVariant { get; set; } = "primary";
    public string ConfirmText { get; set; } = "Confirm";
    public string ConfirmVariant { get; set; } = "primary";
    public string CancelText { get; set; } = "Cancel";
    public string? FormAction { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var childContent = await output.GetChildContentAsync();

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;

        var confirmButton = FormAction is null
            ? $"""<button type="button" class="btn btn-{Encode(ConfirmVariant)}">{Encode(ConfirmText)}</button>"""
            : $"""<button type="submit" class="btn btn-{Encode(ConfirmVariant)}">{Encode(ConfirmText)}</button>""";

        var modalInner = $"""
            <div class="modal-header">
              <h1 class="modal-title fs-5" id="{Id}Label">{Encode(Title)}</h1>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
            </div>
            <div class="modal-body">
              {childContent.GetContent()}
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">{Encode(CancelText)}</button>
              {confirmButton}
            </div>
            """;

        var modalContent = FormAction is null
            ? modalInner
            : $"""<form method="post" action="{Encode(FormAction)}">{modalInner}</form>""";

        var html = $"""
            <button type="button" class="btn btn-{Encode(TriggerVariant)}" data-bs-toggle="modal" data-bs-target="#{Id}">
              {Encode(TriggerText)}
            </button>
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

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
}
