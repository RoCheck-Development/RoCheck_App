using RoCheck.Core.Activities;

namespace RoCheck.Core.Activities.Sources;

public class PowerShellHistoryActivitySource : IActivitySource
{
    public string Name => "PowerShell History";
    public string Description => "Executed PowerShell commands from PSReadLine history";

    public bool IsAvailable => File.Exists(GetHistoryPath());

    private string GetHistoryPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "PowerShell", "PSReadLine", "ConsoleHost_history.txt");

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();
        var historyPath = GetHistoryPath();

        if (!File.Exists(historyPath))
            return events;

        await Task.Run(() =>
        {
            try
            {
                var fileInfo = new FileInfo(historyPath);
                if (fileInfo.LastWriteTime < since)
                    return;

                var lines = File.ReadAllLines(historyPath);
                var commandCount = 0;





                foreach (var line in lines)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                        continue;


                    var paths = ExtractPathsFromCommand(trimmed);
                    var isDownload = trimmed.Contains("Invoke-WebRequest") || trimmed.Contains("iwr") || trimmed.Contains("curl") || trimmed.Contains("wget");
                    var isExecution = trimmed.Contains("Start-Process") || trimmed.Contains("&") || trimmed.EndsWith(".exe");

                    if (paths.Count > 0)
                    {
                        foreach (var path in paths)
                        {
                            var extension = Path.GetExtension(path).ToLowerInvariant();
                            var isExecutable = extension is ".exe" or ".msi" or ".bat" or ".cmd" or ".ps1" or ".vbs";

                            events.Add(new ActivityEvent
                            {
                                Name = Path.GetFileName(path),
                                Type = isDownload ? ActivityType.Downloaded : (isExecutable ? ActivityType.Started : ActivityType.Other),
                                Timestamp = fileInfo.LastWriteTime,
                                Path = path,
                                Source = "PowerShell History",
                                EvidenceLevel = EvidenceLevel.Unknown,
                                Details = $"Command: {trimmed}\nNote: PowerShell History has no per-command timestamps. Timestamp is file modification time.",
                                FileExists = File.Exists(path)
                            });
                        }
                    }
                    else if (isDownload || isExecution)
                    {
                        events.Add(new ActivityEvent
                        {
                            Name = trimmed.Length > 60 ? trimmed.Substring(0, 60) + "..." : trimmed,
                            Type = isDownload ? ActivityType.Downloaded : ActivityType.Started,
                            Timestamp = fileInfo.LastWriteTime,
                            Path = null,
                            Source = "PowerShell History",
                            EvidenceLevel = EvidenceLevel.Unknown,
                            Details = $"Command: {trimmed}\nNote: PowerShell History has no per-command timestamps."
                        });
                    }

                    commandCount++;
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private List<string> ExtractPathsFromCommand(string command)
    {
        var paths = new List<string>();
        if (string.IsNullOrEmpty(command))
            return paths;


        var matches = System.Text.RegularExpressions.Regex.Matches(command, @"([A-Z]:\\[^\s""']+\.(exe|msi|bat|cmd|ps1|vbs|dll|zip|rar))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            paths.Add(match.Groups[1].Value);
        }


        var relativeMatches = System.Text.RegularExpressions.Regex.Matches(command, @"([^\s""']+\.(exe|msi|bat|cmd|ps1|vbs|dll|zip|rar))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (System.Text.RegularExpressions.Match match in relativeMatches)
        {
            var path = match.Groups[1].Value;
            if (!path.Contains(":\\") && !path.StartsWith("http"))
            {
                paths.Add(path);
            }
        }

        return paths.Distinct().ToList();
    }
}
