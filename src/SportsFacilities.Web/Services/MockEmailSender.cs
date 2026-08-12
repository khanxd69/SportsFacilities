namespace SportsFacilities.Web.Services;

// MOCK — logs the "email" instead of sending one. Swap for a real provider in Phase 15.
// Keeping this isolated behind IEmailSender is what makes that swap a one-line change in
// Program.cs rather than a rewrite of every caller.
public class MockEmailSender(ILogger<MockEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string toEmail, string subject, string body)
    {
        logger.LogInformation("[MOCK EMAIL] To: {ToEmail} | Subject: {Subject}\n{Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
