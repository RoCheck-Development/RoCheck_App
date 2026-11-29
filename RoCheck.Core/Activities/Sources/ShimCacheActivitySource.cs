using Microsoft.Win32;
using RoCheck.Core.Activities;
using System.Text;

namespace RoCheck.Core.Activities.Sources;

public class ShimCacheActivitySource : IActivitySource
{
    private const string KeyPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\AppCompatCache";
    private const string ValueName = "AppCompatCache";

    private static readonly DateTime MinPlausibleYear = new(1990, 1, 1);
    private static readonly DateTime MaxPlausibleYear = new(2100, 1, 1);

    public string Name => "ShimCache";
    public string Description => "Executed programs from Windows ShimCache (AppCompatCache)";

    public bool IsAvailable
    {
        get
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
                return key?.GetValue(ValueName) is byte[] { Length: > 0 };
            }
            catch
            {
                return false;
            }
        }
    }

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
                if (key?.GetValue(ValueName) is not byte[] data || data.Length == 0)
                    return;

                var executions = ExtractExecutions(data);

                foreach (var (path, lastExecutionUtc) in executions)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var localTime = lastExecutionUtc.ToLocalTime();
                    if (localTime < since)
                        continue;

                    var exists = File.Exists(path);
                    var fileName = Path.GetFileName(path);

                    events.Add(new ActivityEvent
                    {
                        Name = string.IsNullOrEmpty(fileName) ? path : fileName,
                        Type = ActivityType.Started,
                        Timestamp = localTime,
                        Path = path,
                        Source = "ShimCache",
                        EvidenceLevel = EvidenceLevel.Indirect,
                        Details = $"ShimCache entry (AppCompatCache)\n" +
                                  $"Last recorded execution: {localTime:yyyy-MM-dd HH:mm:ss}\n\n" +
                                  "Note: The ShimCache is a Windows artifact updated by the system when " +
                                  "files are executed. It shows that the file was executed on this PC, " +
                                  "but not necessarily by which user or for what purpose. The timestamp " +
                                  "is the last known run.",
                        FileExists = exists,
                        FileSize = exists ? FormatBytes(new FileInfo(path).Length) : null
                    });
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    internal static List<(string Path, DateTime LastExecutionUtc)> ExtractExecutions(byte[] data)
    {
        var results = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < data.Length - 12; i++)
        {

            var b0 = data[i];
            var isLetter = (b0 >= 'A' && b0 <= 'Z') || (b0 >= 'a' && b0 <= 'z');
            if (!isLetter ||
                data[i + 1] != 0 ||
                data[i + 2] != ':' || data[i + 3] != 0 ||
                data[i + 4] != '\\' || data[i + 5] != 0)
            {
                continue;
            }


            var sb = new StringBuilder(260);
            var j = i;
            var maxEnd = Math.Min(i + 1040, data.Length - 1);

            while (j < maxEnd)
            {
                var c = BitConverter.ToUInt16(data, j);
                if (c == 0 || c < 32 || c > 0xFF)
                    break;
                sb.Append((char)c);
                j += 2;
            }

            var path = sb.ToString();
            if (path.Length < 5 || !path.Contains('\\'))
            {
                i = j;
                continue;
            }


            if (j + 8 <= data.Length)
            {
                var fileTime = BitConverter.ToInt64(data, j);
                try
                {
                    var dt = DateTime.FromFileTimeUtc(fileTime);
                    if (dt >= MinPlausibleYear && dt <= MaxPlausibleYear)
                    {
                        if (!results.TryGetValue(path, out var existing) || dt > existing)
                            results[path] = dt;
                    }
                }
                catch
                {

                }
            }

            i = j;
        }

        return results.Select(kvp => (kvp.Key, kvp.Value)).ToList();
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
    }
}
