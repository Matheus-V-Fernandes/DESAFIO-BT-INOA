using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace StockQuoteAlert;

public class EmailService(SmtpSettings settings, string destinationEmail) : IAlertService
{
    public async Task SendAlertAsync(string subject, string body, CancellationToken cancellationToken)
    {
        // Montagem da da mensagem 
        var msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(settings.FromName, settings.FromEmail));
        msg.To.Add(MailboxAddress.Parse(destinationEmail));
        msg.Subject = subject;
        msg.Body = new TextPart("plain") { Text = body };

        // Abertura da conexão SMTP
        using var client = new SmtpClient();
        await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.Auto, cancellationToken);

        // Autenticação (quando há credenciais no arquivo de configuração)
        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
        }

        // Transmissão da mensagem
        await client.SendAsync(new SendRequest(msg), cancellationToken);

        // Encerramento da sessão SMTP (Ctrl+C)
        await client.DisconnectAsync(true, cancellationToken);
    }
}