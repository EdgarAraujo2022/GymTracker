using System.Collections.Concurrent;
using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Infrastructure.Services;

public sealed record DevelopmentEmail(Guid Id, string Recipient, string Subject, string Body, DateTimeOffset CreatedAt);

public sealed class DevelopmentEmailOutbox
{
    private readonly ConcurrentQueue<DevelopmentEmail> _messages = new();

    public IReadOnlyCollection<DevelopmentEmail> Messages => _messages.ToArray();

    public void Add(DevelopmentEmail message) => _messages.Enqueue(message);
}

public sealed class DevelopmentEmailSender(DevelopmentEmailOutbox outbox, IClock clock) : IEmailSender
{
    public bool IsAvailable => true;

    public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        outbox.Add(new DevelopmentEmail(Guid.NewGuid(), recipient, subject, body, clock.UtcNow));
        return Task.CompletedTask;
    }
}

public sealed class UnavailableEmailSender : IEmailSender
{
    public bool IsAvailable => false;

    public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("No email provider is configured for this environment.");
}