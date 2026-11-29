using Microsoft.Data.Sqlite;
using RoCheck.Core.Activities;

namespace RoCheck.Core.Activities.Sources;

public class BrowserDownloadActivitySource : IActivitySource
{
    public string Name => "Browser Downloads";
    public string Description => "Downloaded files from Chrome/Edge browser histories";

    public bool IsAvailable => GetBrowserHistoryPaths().Any(File.Exists);

    private List<string> GetBrowserHistoryPaths()
    {
        var paths = new List<string>();
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);


        var chromePath = Path.Combine(localAppData, "Google", "Chrome", "User Data", "Default", "History");
        if (File.Exists(chromePath))
            paths.Add(chromePath);


        var chromeProfile1 = Path.Combine(localAppData, "Google", "Chrome", "User Data", "Profile 1", "History");
        if (File.Exists(chromeProfile1))
            paths.Add(chromeProfile1);


        var edgePath = Path.Combine(localAppData, "Microsoft", "Edge", "User Data", "Default", "History");
        if (File.Exists(edgePath))
            paths.Add(edgePath);


        var edgeProfile1 = Path.Combine(localAppData, "Microsoft", "Edge", "User Data", "Profile 1", "History");
        if (File.Exists(edgeProfile1))
            paths.Add(edgeProfile1);

        return paths;
    }

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();
        var historyPaths = GetBrowserHistoryPaths();

        foreach (var historyPath in historyPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var browserName = historyPath.Contains("Chrome") ? "Chrome" : "Edge";
            var profileName = Path.GetDirectoryName(historyPath)?.Split('\\').LastOrDefault() ?? "Default";

            try
            {
                var browserEvents = await ReadBrowserHistoryAsync(historyPath, browserName, profileName, since, cancellationToken);
                events.AddRange(browserEvents);
            }
            catch (Exception)
            {

            }
        }

        return events;
    }

    private async Task<List<ActivityEvent>> ReadBrowserHistoryAsync(string historyPath, string browserName, string profileName, DateTime since, CancellationToken cancellationToken)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {


            var tempPath = Path.Combine(Path.GetTempPath(), $"RoCheck_History_{Guid.NewGuid()}.db");

            try
            {
                File.Copy(historyPath, tempPath, true);

                using var connection = new SqliteConnection($"Data Source={tempPath}");
                connection.Open();


                var sinceChromeTime = (long)(since - new DateTime(1601, 1, 1)).TotalMicroseconds;

                using var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT
                        target_path,
                        tab_url,
                        start_time,
                        end_time,
                        total_bytes,
                        state,
                        mime_type,
                        danger_type
                    FROM downloads
                    WHERE start_time >= @sinceTime
                    ORDER BY start_time DESC";

                command.Parameters.AddWithValue("@sinceTime", sinceChromeTime);

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var targetPath = reader.IsDBNull(0) ? "" : reader.GetString(0);
                    var tabUrl = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    var startTimeMicroseconds = reader.IsDBNull(2) ? 0L : reader.GetInt64(2);
                    var endTimeMicroseconds = reader.IsDBNull(3) ? 0L : reader.GetInt64(3);
                    var totalBytes = reader.IsDBNull(4) ? 0L : reader.GetInt64(4);
                    var state = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
                    var mimeType = reader.IsDBNull(6) ? "" : reader.GetString(6);
                    var dangerType = reader.IsDBNull(7) ? "" : reader.GetString(7);

                    if (string.IsNullOrEmpty(targetPath))
                        continue;


                    var timestamp = new DateTime(1601, 1, 1).AddMicroseconds(startTimeMicroseconds);
                    var endTimestamp = endTimeMicroseconds > 0
                        ? new DateTime(1601, 1, 1).AddMicroseconds(endTimeMicroseconds)
                        : timestamp;

                    var extension = Path.GetExtension(targetPath).ToLowerInvariant();
                    var isExecutable = extension is ".exe" or ".msi" or ".bat" or ".cmd" or ".ps1" or ".vbs" or ".jar";


                    if (timestamp < since)
                        continue;

                    var stateText = state switch
                    {
                        0 => "In Progress",
                        1 => "Completed",
                        2 => "Cancelled",
                        3 => "Interrupted",
                        4 => "Error",
                        _ => "Unknown"
                    };

                    events.Add(new ActivityEvent
                    {
                        Name = Path.GetFileName(targetPath),
                        Type = ActivityType.Downloaded,
                        Timestamp = timestamp,
                        Path = targetPath,
                        Source = $"Browser: {browserName} ({profileName})",
                        EvidenceLevel = EvidenceLevel.Confirmed,
                        Details = $"URL: {tabUrl}\nStatus: {stateText}\nSize: {FormatBytes(totalBytes)}\nMIME-Type: {mimeType}\nEnd: {endTimestamp:yyyy-MM-dd HH:mm:ss}",
                        FileExists = File.Exists(targetPath),
                        FileSize = FormatBytes(totalBytes)
                    });
                }
            }
            finally
            {
                try { File.Delete(tempPath); } catch { }
            }
        }, cancellationToken);

        return events;
    }

    private string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
    }
}
