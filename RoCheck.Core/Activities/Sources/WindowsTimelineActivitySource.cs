using RoCheck.Core.Activities;
using System.Data.SQLite;
using System.IO;
using System.Text.Json;

namespace RoCheck.Core.Activities.Sources;

public class WindowsTimelineActivitySource : IActivitySource
{
    public string Name => "Windows Timeline";
    public string Description => "App usage times from Windows Timeline (ActivitiesCache.db)";

    public bool IsAvailable => true;

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {

                var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var connectedDevicesPath = Path.Combine(localAppData, "ConnectedDevicesPlatform");

                if (!Directory.Exists(connectedDevicesPath))
                    return;


                var dbFiles = Directory.GetFiles(connectedDevicesPath, "ActivitiesCache.db", SearchOption.AllDirectories);

                foreach (var dbFile in dbFiles)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var dbEvents = ReadActivitiesCache(dbFile, since);
                        events.AddRange(dbEvents);
                    }
                    catch (Exception)
                    {

                    }
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private List<ActivityEvent> ReadActivitiesCache(string dbPath, DateTime since)
    {
        var events = new List<ActivityEvent>();


        var tempPath = Path.Combine(Path.GetTempPath(), $"rocheck_timeline_{Guid.NewGuid()}.db");
        File.Copy(dbPath, tempPath, true);

        try
        {
            using var connection = new SQLiteConnection($"Data Source={tempPath};Mode=ReadOnly");
            connection.Open();



            var query = @"
                SELECT
                    AppId,
                    StartTime,
                    EndTime,
                    Payload
                FROM Activity
                WHERE StartTime >= @since
                ORDER BY StartTime DESC
                LIMIT 1000";

            using var command = new SQLiteCommand(query, connection);
            command.Parameters.AddWithValue("@since", new DateTimeOffset(since).ToUnixTimeSeconds());

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                try
                {
                    var appId = reader["AppId"]?.ToString() ?? "";
                    var startTime = reader["StartTime"]?.ToString() ?? "";
                    var endTime = reader["EndTime"]?.ToString() ?? "";
                    var payloadBytes = reader["Payload"] as byte[];
                    var payload = payloadBytes != null ? System.Text.Encoding.UTF8.GetString(payloadBytes) : "";


                    DateTime? startDateTime = null;
                    DateTime? endDateTime = null;

                    if (long.TryParse(startTime, out var startUnix))
                        startDateTime = DateTimeOffset.FromUnixTimeSeconds(startUnix).UtcDateTime;
                    else if (DateTime.TryParse(startTime, out var startParsed))
                        startDateTime = startParsed;

                    if (long.TryParse(endTime, out var endUnix) && endUnix > 0)
                        endDateTime = DateTimeOffset.FromUnixTimeSeconds(endUnix).UtcDateTime;
                    else if (DateTime.TryParse(endTime, out var endParsed))
                        endDateTime = endParsed;

                    if (startDateTime == null || startDateTime < since)
                        continue;


                    var appName = ExtractAppName(appId, payload);
                    var appPath = ExtractAppPath(appId, payload);


                    string? duration = null;
                    if (startDateTime.HasValue && endDateTime.HasValue)
                    {
                        var span = endDateTime.Value - startDateTime.Value;
                        if (span.TotalMinutes > 0)
                            duration = $"{span.TotalHours:F1}h {span.Minutes}m";
                    }

                    events.Add(new ActivityEvent
                    {
                        Name = appName,
                        Type = ActivityType.Started,
                        Timestamp = startDateTime.Value,
                        EndTimestamp = endDateTime,
                        Path = appPath,
                        Source = "Windows Timeline",
                        EvidenceLevel = EvidenceLevel.Indirect,
                        Details = $"AppId: {appId}\nStart: {startDateTime:yyyy-MM-dd HH:mm:ss}\nEnd: {(endDateTime.HasValue ? endDateTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "running")}\nDuration: {duration ?? "unknown"}\nPayload: {payload.Substring(0, Math.Min(200, payload.Length))}",
                        FileExists = !string.IsNullOrEmpty(appPath) && File.Exists(appPath)
                    });
                }
                catch
                {

                }
            }
        }
        finally
        {
            File.Delete(tempPath);
        }

        return events;
    }

    private string ExtractAppName(string appId, string payload)
    {

        if (!string.IsNullOrEmpty(appId))
        {

            if (appId.StartsWith("["))
            {
                try
                {
                    var json = System.Text.Json.JsonDocument.Parse(appId);
                    if (json.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        foreach (var item in json.RootElement.EnumerateArray())
                        {
                            if (item.TryGetProperty("application", out var appProp))
                            {
                                var appName = appProp.GetString();
                                if (!string.IsNullOrEmpty(appName))
                                {

                                    var lastDot = appName.LastIndexOf('.');
                                    return lastDot > 0 ? appName.Substring(lastDot + 1) : appName;
                                }
                            }
                        }
                    }
                }
                catch
                {

                }
            }


            var parts = appId.Split('!');
            if (parts.Length > 0)
            {
                var namePart = parts[0];
                var lastDot = namePart.LastIndexOf('.');
                if (lastDot > 0)
                    return namePart.Substring(0, lastDot);
                return namePart;
            }
        }


        if (!string.IsNullOrEmpty(payload))
        {
            var match = System.Text.RegularExpressions.Regex.Match(payload, @"""(?:appName|name)"":""([^""]+)""");
            if (match.Success)
                return match.Groups[1].Value;
        }

        return "Unknown App";
    }

    private string? ExtractAppPath(string appId, string payload)
    {


        if (!string.IsNullOrEmpty(payload))
        {
            var match = System.Text.RegularExpressions.Regex.Match(payload, @"""(?:appPath|path|filePath)"":""([^""]+)""");
            if (match.Success)
                return match.Groups[1].Value.Replace("\\\\", "\\");
        }


        if (!string.IsNullOrEmpty(appId))
        {
            var match = System.Text.RegularExpressions.Regex.Match(appId, @"^([A-Za-z0-9._]+)_");
            if (match.Success)
                return match.Groups[1].Value;
        }

        return null;
    }
}
