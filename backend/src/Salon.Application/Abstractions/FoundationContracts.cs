namespace Salon.Application.Abstractions;

public interface ICurrentUserContext
{
    long? UserId { get; }
    long? SalonId { get; }
    long? BranchId { get; }
    bool IsAuthenticated { get; }
}

public interface INotificationDispatcher
{
    Task QueueAsync(
        string channel,
        string destination,
        string templateCode,
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken = default);
}
