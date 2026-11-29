using RoCheck.Core.Activities;
using RoCheck.Core.Utilities;

namespace RoCheck.Core.Activities;

public class ActivityScanner
{
    private readonly List<IActivitySource> _sources;
    private readonly IFileHashProvider _hashProvider;

    public event Action<string>? StatusChanged;

    public ActivityScanner(IEnumerable<IActivitySource> sources, IFileHashProvider hashProvider)
    {
        _sources = sources.ToList();
        _hashProvider = hashProvider;
    }

    public async Task<ActivityScanResult> ScanAsync(DateTime? since = null, CancellationToken cancellationToken = default)
    {
        var timeRangeEnd = DateTime.Now;
        var timeRangeStart = since ?? timeRangeEnd.AddHours(-24);

        var result = new ActivityScanResult
        {
            ScanStartTime = DateTime.Now,
            TimeRangeStart = timeRangeStart,
            TimeRangeEnd = timeRangeEnd
        };

        StatusChanged?.Invoke("Scanning activity sources...");

        var allEvents = new List<ActivityEvent>();
        var seenKeys = new HashSet<string>();

        foreach (var source in _sources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!source.IsAvailable)
            {
                result.FailedSources.Add($"{source.Name} (unavailable)");
                continue;
            }

            StatusChanged?.Invoke($"Checking {source.Name}...");

            try
            {
                var events = await source.CollectAsync(timeRangeStart, cancellationToken);
                result.CompletedSources.Add(source.Name);

                foreach (var evt in events)
                {
                    if (evt.Timestamp < timeRangeStart || evt.Timestamp > timeRangeEnd)
                        continue;

                    if (!seenKeys.Add(evt.DedupKey))
                        continue;

                    allEvents.Add(evt);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                result.FailedSources.Add($"{source.Name}: {ex.Message}");
            }
        }

        StatusChanged?.Invoke("Computing hashes for existing files...");
        foreach (var evt in allEvents.Where(e => e.FileExists && e.Path != null &&
            (e.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
             e.Path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
             e.Path.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                evt.Hash = await _hashProvider.ComputeSha256Async(evt.Path!);
            }
            catch
            {
            }
        }

        result.Events = allEvents.OrderByDescending(e => e.Timestamp).ToList();

        result.EventsByType = result.Events
            .GroupBy(e => e.Type.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        result.ScanEndTime = DateTime.Now;
        result.Limitations = GenerateLimitations(result);

        StatusChanged?.Invoke($"Scan complete: {result.Events.Count} events found");

        return result;
    }

    private string GenerateLimitations(ActivityScanResult result)
    {
        var limitations = new List<string>
        {
            "Windows does not automatically log every program execution, download, or deletion.",
            "Data completeness depends on available Windows artifacts.",
            "Entries marked 'Indirect' or 'Unknown' evidence are not confirmed facts.",
            "Normal programs and legitimate activities may also appear in the overview."
        };

        if (result.FailedSources.Count > 0)
        {
            limitations.Add($"Unavailable sources: {string.Join(", ", result.FailedSources)}");
        }

        return string.Join("\n", limitations);
    }
}
