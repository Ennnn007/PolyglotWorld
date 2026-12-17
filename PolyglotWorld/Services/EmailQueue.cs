using System.Threading.Channels;

namespace PolyglotWorld.Services;

public record EmailJob(string To, string Subject, string Body, bool IsHtml);

public interface IEmailQueue
{
    /// <summary>Puts an email in the line. Returns at once; a background worker sends it.</summary>
    void Enqueue(string to, string subject, string body, bool isHtml = true);
}

/// <summary>Holds emails waiting to be sent, so a page never waits for Gmail.</summary>
public class EmailQueue : IEmailQueue
{
    private readonly Channel<EmailJob> _channel = Channel.CreateBounded<EmailJob>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite });

    public ChannelReader<EmailJob> Reader => _channel.Reader;

    public void Enqueue(string to, string subject, string body, bool isHtml = true) =>
        _channel.Writer.TryWrite(new EmailJob(to, subject, body, isHtml));
}

/// <summary>Background worker: sends the queued emails one by one.</summary>
public class EmailQueueService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<EmailQueueService> _logger;

    public EmailQueueService(EmailQueue queue, IServiceScopeFactory scopes, ILogger<EmailQueueService> logger)
    {
        _queue = queue;
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var job in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    await sender.SendAsync(job.To, job.Subject, job.Body, job.IsHtml);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Queued email to {To} failed.", job.To);
                }
            }
        }
        catch (OperationCanceledException) { /* the app is shutting down */ }
    }
}
