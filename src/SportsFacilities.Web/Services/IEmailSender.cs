namespace SportsFacilities.Web.Services;

// Abstraction so the rest of the app never depends on a specific email provider.
// Real credential-email provider is Phase 15 (Dev-Docs architecture-checkpoint.md §1 Phase 15)
// — until then, MockEmailSender is registered instead.
public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body);
}
