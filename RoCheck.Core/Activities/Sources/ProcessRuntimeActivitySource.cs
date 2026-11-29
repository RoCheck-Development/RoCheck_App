using RoCheck.Core.Activities;
using System.Diagnostics.Eventing.Reader;

namespace RoCheck.Core.Activities.Sources;

public class ProcessRuntimeActivitySource : IActivitySource
{
    public string Name => "Process Runtime";
    public string Description => "Process runtimes from Windows Security Event Log (4688/4689)";

    public bool IsAvailable => true;

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {

                var query = new EventLogQuery("Security",
                    PathType.LogName,
                    $"*[System[(EventID=4688 or EventID=4689) and TimeCreated[@SystemTime >= '{since:o}']]]");

                using var reader = new EventLogReader(query);
                EventRecord? record;
                while ((record = reader.ReadEvent()) != null)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var timeCreated = record.TimeCreated;
                        if (timeCreated == null || timeCreated < since)
                            continue;

                        var eventId = record.Id;
                        var processId = record.Properties.ElementAtOrDefault(3)?.Value?.ToString() ?? "";
                        var processName = record.Properties.FirstOrDefault()?.Value?.ToString() ?? "";
                        var commandLine = record.Properties.ElementAtOrDefault(8)?.Value?.ToString() ?? "";
                        var userName = record.Properties.ElementAtOrDefault(5)?.Value?.ToString() ?? "";


                        var filePath = ExtractPathFromCommandLine(commandLine) ?? processName;
                        if (string.IsNullOrEmpty(filePath))
                            continue;

                        var eventType = eventId == 4688 ? ActivityType.Started : ActivityType.Other;
                        var eventName = eventId == 4688 ? "Process Started" : "Process Ended";

                        events.Add(new ActivityEvent
                        {
                            Name = Path.GetFileName(filePath),
                            Type = eventType,
                            Timestamp = timeCreated.Value,
                            Path = filePath,
                            Source = $"Event Log: Security {eventId}",
                            EvidenceLevel = EvidenceLevel.Confirmed,
                            Details = $"{eventName}\nProcess ID: {processId}\nUser: {userName}\nCommandLine: {commandLine}\nTime: {timeCreated:yyyy-MM-dd HH:mm:ss}",
                            FileExists = File.Exists(filePath)
                        });
                    }
                    catch
                    {

                    }
                    finally
                    {
                        record.Dispose();
                    }
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);


        return CorrelateProcessEvents(events);
    }

    private List<ActivityEvent> CorrelateProcessEvents(List<ActivityEvent> events)
    {
        var result = new List<ActivityEvent>();
        var processStarts = new Dictionary<string, ActivityEvent>();

        foreach (var evt in events.OrderBy(e => e.Timestamp))
        {
            var processKey = $"{evt.Path}|{evt.Details?.Split('\n').FirstOrDefault()?.Split(':').LastOrDefault()?.Trim() ?? ""}";

            if (evt.Type == ActivityType.Started)
            {

                if (!processStarts.ContainsKey(processKey))
                    processStarts[processKey] = evt;
            }
            else
            {

                if (processStarts.TryGetValue(processKey, out var startEvt))
                {

                    var combined = new ActivityEvent
                    {
                        Name = startEvt.Name,
                        Type = ActivityType.Started,
                        Timestamp = startEvt.Timestamp,
                        EndTimestamp = evt.Timestamp,
                        Path = startEvt.Path,
                        Source = "Event Log: Process Runtime",
                        EvidenceLevel = EvidenceLevel.Confirmed,
                        Details = $"Process runtime\nStart: {startEvt.Timestamp:yyyy-MM-dd HH:mm:ss}\nEnd: {evt.Timestamp:yyyy-MM-dd HH:mm:ss}\nDuration: {(evt.Timestamp - startEvt.Timestamp).TotalMinutes:F1} minutes",
                        FileExists = startEvt.FileExists
                    };
                    result.Add(combined);
                    processStarts.Remove(processKey);
                }
                else
                {

                    result.Add(evt);
                }
            }
        }


        foreach (var start in processStarts.Values)
        {
            result.Add(start);
        }

        return result;
    }

    private string? ExtractPathFromCommandLine(string commandLine)
    {
        if (string.IsNullOrEmpty(commandLine))
            return null;

        var match = System.Text.RegularExpressions.Regex.Match(commandLine, @"""([^""]+\.(exe|msi|bat|cmd|ps1|vbs))""", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success)
            return match.Groups[1].Value;

        match = System.Text.RegularExpressions.Regex.Match(commandLine, @"([A-Z]:\\[^\s]+\.(exe|msi|bat|cmd|ps1|vbs))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success)
            return match.Groups[1].Value;

        return null;
    }
}
