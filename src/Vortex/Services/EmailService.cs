using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Vortex.Interfaces;

namespace Vortex.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        var host     = _config["Email:SmtpHost"];
        var user     = _config["Email:SmtpUser"];
        var password = _config["Email:SmtpPassword"];

        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(password))
        {
            _logger.LogWarning("[EmailService] SMTP no configurado — email a {To} omitido", to);
            return;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Vortex BankOS", _config["Email:From"] ?? user));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(
                host,
                int.Parse(_config["Email:SmtpPort"] ?? "587"),
                SecureSocketOptions.StartTls
            );
            await client.AuthenticateAsync(user, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            _logger.LogInformation("[EmailService] Email enviado a {To}", to);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EmailService] Error enviando email a {To}", to);
        }
    }
}
