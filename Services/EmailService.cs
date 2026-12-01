using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using PharmaDesk.Models;

namespace PharmaDesk.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<bool> SendAsync(string toAddress, string subject, string htmlBody)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(toAddress));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();

            // Do not wait forever if the mail server is down
            client.Timeout = 10_000;
            var security = _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
            await client.ConnectAsync(_settings.Host, _settings.Port, security);

            // Only log in when a user name is set (a dev mailbox needs no login)
            if (!string.IsNullOrEmpty(_settings.UserName))
            {
                await client.AuthenticateAsync(_settings.UserName, _settings.Password);
            }

            // MailKit 5 sends a SendRequest that wraps the message
            await client.SendAsync(new SendRequest(message));
            await client.DisconnectAsync(true);
            return true;
        }
        catch (Exception ex)
        {
            // A failed email must never break the request
            _logger.LogError(ex, "Could not send email to {To}", toAddress);
            return false;
        }
    }
}
