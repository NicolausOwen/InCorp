using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace WMS_UnitedTracors_Blazor.Services;

public class EmailService : IEmailService
{
    private readonly SmtpSettings _smtpSettings;
    private readonly ILogger<EmailService> _logger;
    private static readonly SemaphoreSlim _emailSemaphore = new(1, 1);

    public EmailService(IOptions<SmtpSettings> smtpSettings, ILogger<EmailService> logger)
    {
        _smtpSettings = smtpSettings.Value;
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string body) =>
        SendAsync(toEmail, null, subject, body);

    public Task SendEmailToMultipleAsync(IEnumerable<string> toEmails, string subject, string body) =>
        SendAsync(null, toEmails, subject, body);

    private async Task SendAsync(string? recipient, IEnumerable<string>? recipients, string subject, string body)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_smtpSettings.Host))
                throw new InvalidOperationException("SMTP Host is not configured.");

            using var message = new MailMessage
            {
                From = new MailAddress(_smtpSettings.FromEmail, _smtpSettings.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            var useBcc = recipients != null;
            var addresses = useBcc ? message.Bcc : message.To;
            if (recipients != null)
            {
                foreach (var address in recipients.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct())
                    addresses.Add(address);
            }
            else if (!string.IsNullOrWhiteSpace(recipient))
            {
                addresses.Add(recipient);
            }
            if (addresses.Count == 0)
                throw new ArgumentException("At least one email recipient is required.", nameof(recipients));
            if (useBcc)
                message.To.Add(_smtpSettings.FromEmail);

            const int maxAttempts = 3;
            int delayMs = 2000;
            await _emailSemaphore.WaitAsync();
            try
            {
                for (int attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    try
                    {
                        using var client = new SmtpClient(_smtpSettings.Host, _smtpSettings.Port)
                        {
                            UseDefaultCredentials = false,
                            Credentials = new NetworkCredential(_smtpSettings.Username, _smtpSettings.Password),
                            EnableSsl = _smtpSettings.EnableSsl,
                            DeliveryMethod = SmtpDeliveryMethod.Network
                        };

                        await client.SendMailAsync(message);
                        _logger.LogInformation("Email sent to {Count} recipients with subject: {Subject}", addresses.Count, subject);
                        return;
                    }
                    catch (SmtpException ex) when (attempt < maxAttempts)
                    {
                        _logger.LogWarning(ex, "SMTP send attempt {Attempt} of {MaxAttempts} failed; retrying in {Delay}ms", attempt, maxAttempts, delayMs);
                        await Task.Delay(delayMs);
                        delayMs *= 2;
                    }
                }
            }
            finally
            {
                _emailSemaphore.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email delivery failed with subject: {Subject}", subject);
            throw;
        }
    }
}
