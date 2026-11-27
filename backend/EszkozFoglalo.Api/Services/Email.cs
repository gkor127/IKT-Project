using System.Threading.Channels;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EszkozFoglalo.Api.Services;

public record EmailMessage(string To, string Subject, string Body);

// Az e-maileket nem a kérés közben küldjük (lassú lehet, vagy hibázhat), hanem sorba tesszük,
// és egy háttérszolgáltatás küldi el őket. Így egy SMTP-hiba nem rontja el pl. a foglalást.
public class EmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);

    // Tesztekhez
    public bool TryDequeue(out EmailMessage message) => _channel.Reader.TryRead(out message!);
}

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}

// SMTP-beállítások környezeti változókból
public class SmtpOptions
{
    public string? Host { get; init; }
    public int Port { get; init; } = 587;
    public string? User { get; init; }
    public string? Password { get; init; }
    public string From { get; init; } = "eszkozfoglalo@iskola.local";
    public bool StartTls { get; init; } = true;

    public bool Enabled => !string.IsNullOrWhiteSpace(Host);

    public static SmtpOptions FromConfig(IConfiguration c) => new()
    {
        Host = c["SMTP_HOST"],
        Port = int.TryParse(c["SMTP_PORT"], out var p) ? p : 587,
        User = c["SMTP_USER"],
        Password = c["SMTP_PASSWORD"],
        From = string.IsNullOrWhiteSpace(c["SMTP_FROM"]) ? "eszkozfoglalo@iskola.local" : c["SMTP_FROM"]!,
        StartTls = !string.Equals(c["SMTP_STARTTLS"], "false", StringComparison.OrdinalIgnoreCase)
    };
}

public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;

    public SmtpEmailSender(SmtpOptions options) => _options = options;

    public async Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress("Eszközfoglaló", _options.From));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new TextPart("plain") { Text = message.Body };

        using var client = new SmtpClient();
        var security = _options.StartTls ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.None;
        await client.ConnectAsync(_options.Host, _options.Port, security, ct);
        if (!string.IsNullOrEmpty(_options.User))
            await client.AuthenticateAsync(_options.User, _options.Password, ct);
        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(true, ct);
    }
}

// Ha nincs SMTP beállítva: a levelet csak a naplóba írjuk (fejlesztéshez, teszthez)
public class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _log;

    public LogEmailSender(ILogger<LogEmailSender> log) => _log = log;

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        _log.LogInformation("[E-MAIL, nincs SMTP] Címzett: {To} | Tárgy: {Subject}", message.To, message.Subject);
        return Task.CompletedTask;
    }
}

public class EmailBackgroundService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly ILogger<EmailBackgroundService> _log;

    public EmailBackgroundService(EmailQueue queue, IEmailSender sender, ILogger<EmailBackgroundService> log)
    {
        _queue = queue;
        _sender = sender;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.ReadAllAsync(stoppingToken))
        {
            // 3 próbálkozás, növekvő várakozással
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    await _sender.SendAsync(message, stoppingToken);
                    break;
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _log.LogWarning(ex, "E-mail küldése sikertelen ({Attempt}/3): {To} – {Subject}", attempt, message.To, message.Subject);
                    if (attempt < 3) await Task.Delay(TimeSpan.FromSeconds(5 * attempt), stoppingToken);
                }
            }
        }
    }
}
