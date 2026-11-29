using RoCheck.Core.Activities;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;

namespace RoCheck.Core.Activities.Sources;

public class EventLogActivitySource : IActivitySource
{
    public string Name => "Event Log";
    public string Description => "Program executions from Windows Event Logs (Security 4688, if enabled)";

    public bool IsAvailable => true;

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();


        var securityEvents = await ReadSecurityLogAsync(since, cancellationToken);
        events.AddRange(securityEvents);


        var powershellEvents = await ReadPowerShellLogAsync(since, cancellationToken);
        events.AddRange(powershellEvents);

        return events;
    }

    private async Task<List<ActivityEvent>> ReadSecurityLogAsync(DateTime since, CancellationToken cancellationToken)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {

                using var log = new EventLog("Security");
                if (log.Entries.Count == 0)
                    return;

                var query = new EventLogQuery("Security",
                    PathType.LogName,
                    $"*[System[(EventID=4688) and TimeCreated[@SystemTime >= '{since:o}']]]");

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

                        var processName = record.Properties.FirstOrDefault()?.Value?.ToString() ?? "";
                        var processId = record.Properties.ElementAtOrDefault(3)?.Value?.ToString() ?? "";
                        var commandLine = record.Properties.ElementAtOrDefault(8)?.Value?.ToString() ?? "";
                        var userName = record.Properties.ElementAtOrDefault(5)?.Value?.ToString() ?? "";


                        var filePath = ExtractPathFromCommandLine(commandLine) ?? processName;

                        if (string.IsNullOrEmpty(filePath))
                            continue;

                        events.Add(new ActivityEvent
                        {
                            Name = Path.GetFileName(filePath),
                            Type = ActivityType.Started,
                            Timestamp = timeCreated.Value,
                            Path = filePath,
                            Source = $"Event Log: Security 4688",
                            EvidenceLevel = EvidenceLevel.Confirmed,
                            Details = $"Process ID: {processId}\nUser: {userName}\nCommandLine: {commandLine}",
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

        return events;
    }

    private async Task<List<ActivityEvent>> ReadPowerShellLogAsync(DateTime since, CancellationToken cancellationToken)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {
                var query = new EventLogQuery("Microsoft-Windows-PowerShell/Operational",
                    PathType.LogName,
                    $"*[System[(EventID=4103 or EventID=4104) and TimeCreated[@SystemTime >= '{since:o}']]]");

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
                        var message = record.FormatDescription() ?? "";


                        var paths = ExtractPathsFromText(message);
                        var commands = ExtractCommandsFromText(message);

                        foreach (var path in paths)
                        {
                            var extension = Path.GetExtension(path).ToLowerInvariant();
                            var isExecutable = extension is ".exe" or ".ps1" or ".bat" or ".cmd" or ".msi";

                            events.Add(new ActivityEvent
                            {
                                Name = Path.GetFileName(path),
                                Type = isExecutable ? ActivityType.Started : ActivityType.Other,
                                Timestamp = timeCreated.Value,
                                Path = path,
                                Source = $"Event Log: PowerShell {eventId}",
                                EvidenceLevel = EvidenceLevel.Confirmed,
                                Details = $"Event ID: {eventId}\nNachricht: {message.Substring(0, Math.Min(500, message.Length))}"
                            });
                        }


                        if (paths.Count == 0 && commands.Count > 0)
                        {
                            foreach (var cmd in commands.Take(5))
                            {
                                events.Add(new ActivityEvent
                                {
                                    Name = cmd.Length > 50 ? cmd.Substring(0, 50) + "..." : cmd,
                                    Type = ActivityType.Other,
                                    Timestamp = timeCreated.Value,
                                    Path = null,
                                    Source = $"Event Log: PowerShell {eventId}",
                                    EvidenceLevel = EvidenceLevel.Confirmed,
                                    Details = $"Event ID: {eventId}\nCommand: {cmd}"
                                });
                            }
                        }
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

        return events;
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

    private List<string> ExtractPathsFromText(string text)
    {
        var paths = new List<string>();
        if (string.IsNullOrEmpty(text))
            return paths;

        var matches = System.Text.RegularExpressions.Regex.Matches(text, @"([A-Z]:\\[^\s""']+\.(exe|msi|bat|cmd|ps1|vbs|dll))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            paths.Add(match.Groups[1].Value);
        }

        return paths.Distinct().ToList();
    }

    private List<string> ExtractCommandsFromText(string text)
    {
        var commands = new List<string>();
        if (string.IsNullOrEmpty(text))
            return commands;


        var lines = text.Split('\n');
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith(".") || trimmed.StartsWith("Invoke-") || trimmed.StartsWith("Get-") || trimmed.StartsWith("Set-"))
            {
                commands.Add(trimmed);
            }
        }

        return commands;
    }
}
