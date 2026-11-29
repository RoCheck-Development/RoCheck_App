using RoCheck.Core.Activities;
using RoCheck.Core.Monitoring;
using System.Text.Json;

namespace RoCheck.Core.Activities.Sources;

public class ProcessLogActivitySource : IActivitySource
{
    public string Name => "Process Log";
    public string Description => "Process runtimes from RoCheck's own monitoring (process_log.json)";

    public bool IsAvailable => true;

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {
                var logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "RoCheck",
                    "process_log.json");

                if (!File.Exists(logPath))
                    return;

                var entries = ReadProcessLog(logPath, since);
                events.AddRange(entries);
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private List<ActivityEvent> ReadProcessLog(string logPath, DateTime since)
    {
        var events = new List<ActivityEvent>();
        var processStarts = new Dictionary<string, ProcessLogEntry>();

        try
        {
            var lines = File.ReadAllLines(logPath);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var entry = JsonSerializer.Deserialize<ProcessLogEntry>(line);
                    if (entry == null || entry.StartTime < since)
                        continue;

                    var key = $"{entry.Name}|{entry.Path}";

                    if (entry.Event == "Start")
                    {
                        if (!processStarts.ContainsKey(key))
                            processStarts[key] = entry;
                    }
                    else if (entry.Event == "End")
                    {
                        if (processStarts.TryGetValue(key, out var startEntry))
                        {

                            var duration = entry.EndTime.HasValue
                                ? (entry.EndTime.Value - startEntry.StartTime).TotalMinutes
                                : 0;

                            events.Add(new ActivityEvent
                            {
                                Name = startEntry.Name,
                                Type = ActivityType.Started,
                                Timestamp = startEntry.StartTime,
                                EndTimestamp = entry.EndTime,
                                Path = startEntry.Path,
                                Source = "Process Log",
                                EvidenceLevel = EvidenceLevel.Confirmed,
                                Details = $"Process runtime\nStart: {startEntry.StartTime:yyyy-MM-dd HH:mm:ss}\nEnd: {entry.EndTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "running"}\nDuration: {duration:F1} minutes",
                                FileExists = !string.IsNullOrEmpty(startEntry.Path) && File.Exists(startEntry.Path)
                            });

                            processStarts.Remove(key);
                        }
                    }
                }
                catch
                {

                }
            }


            foreach (var start in processStarts.Values)
            {
                events.Add(new ActivityEvent
                {
                    Name = start.Name,
                    Type = ActivityType.Started,
                    Timestamp = start.StartTime,
                    EndTimestamp = null,
                    Path = start.Path,
                    Source = "Process Log",
                    EvidenceLevel = EvidenceLevel.Confirmed,
                    Details = $"Process started (still running)\nStart: {start.StartTime:yyyy-MM-dd HH:mm:ss}",
                    FileExists = !string.IsNullOrEmpty(start.Path) && File.Exists(start.Path)
                });
            }
        }
        catch
        {

        }

        return events;
    }
}
