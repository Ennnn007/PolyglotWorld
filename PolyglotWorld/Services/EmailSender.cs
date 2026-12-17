using MailKit.Security;
using MimeKit;

namespace PolyglotWorld.Services;

public interface IEmailSender
{
    /// <summary>true when an SMTP server is set up (appsettings.json / user-secrets, "Email" section)</summary>
    bool IsConfigured { get; }

    /// <summary>Why the last send failed (for the developer while testing). Empty when it worked.</summary>
    string? LastError { get; }

    Task<bool> SendAsync(string to, string subject, string body, bool isHtml = false);
}

/// <summary>
/// Sends real emails through SMTP using MailKit (made for Gmail: smtp.gmail.com, port 587, an App Password).
/// Without a mail account no email is sent, and the code is never shown on the screen.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public string? LastError { get; private set; }

    // the sender address is the Gmail account itself unless "Email:From" says otherwise
    private string? FromAddress =>
        !string.IsNullOrWhiteSpace(_config["Email:From"]) ? _config["Email:From"] : _config["Email:User"];

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["Email:Host"])
        && !string.IsNullOrWhiteSpace(FromAddress)
        && !string.IsNullOrWhiteSpace(_config["Email:Password"]);

    public async Task<bool> SendAsync(string to, string subject, string body, bool isHtml = false)
    {
        LastError = null;

        if (!IsConfigured)
        {
            _logger.LogWarning("Email is not set up. Would have sent to {To}: {Subject}", to, subject);
            return false;
        }

        try
        {
            var host = _config["Email:Host"]!;
            var port = int.TryParse(_config["Email:Port"], out var p) ? p : 587;
            var ssl = !bool.TryParse(_config["Email:EnableSsl"], out var s) || s;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_config["Email:FromName"] ?? "LinguaSphere", FromAddress!));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart(isHtml ? "html" : "plain") { Text = body };

            // 465 = secure from the first byte, 587 = starts plain then upgrades (STARTTLS)
            var security = !ssl ? SecureSocketOptions.None
                         : port == 465 ? SecureSocketOptions.SslOnConnect
                         : SecureSocketOptions.StartTls;

            using var client = new MailKit.Net.Smtp.SmtpClient { Timeout = 20_000 };
            await client.ConnectAsync(host, port, security);

            if (!string.IsNullOrWhiteSpace(_config["Email:User"]))
                await client.AuthenticateAsync(_config["Email:User"], _config["Email:Password"]);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.GetType().Name + ": " + ex.Message;
            _logger.LogError(ex, "Could not send an email to {To}", to);
            return false;
        }
    }
}
