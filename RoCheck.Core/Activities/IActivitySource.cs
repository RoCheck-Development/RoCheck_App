namespace RoCheck.Core.Activities;

public interface IActivitySource
{
    string Name { get; }
    string Description { get; }
    bool IsAvailable { get; }
    Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default);
}
