namespace KaifacSalon.Application.Abstractions;

public interface ICurrentUserContext
{
    Guid? UserId { get; }
    Guid? BranchId { get; }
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
