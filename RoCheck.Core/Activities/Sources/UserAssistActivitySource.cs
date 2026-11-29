using Microsoft.Win32;
using RoCheck.Core.Activities;
using System.Text;

namespace RoCheck.Core.Activities.Sources;

public class UserAssistActivitySource : IActivitySource
{
    private const string UserAssistPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist";

    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".bat", ".cmd", ".ps1", ".vbs", ".scr", ".com", ".lnk", ".msc", ".cpl"
    };

    public string Name => "UserAssist";
    public string Description => "Program launches from UserAssist registry (Shell launches)";

    public bool IsAvailable
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(UserAssistPath);
                return key != null;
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
                using var root = Registry.CurrentUser.OpenSubKey(UserAssistPath);
                if (root == null)
                    return;

                foreach (var subKeyName in root.GetSubKeyNames())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    using var countKey = root.OpenSubKey($@"{subKeyName}\Count");
                    if (countKey == null)
                        continue;

                    foreach (var valueName in countKey.GetValueNames())
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var decoded = Rot13(valueName);
                        if (!LooksLikeProgramEntry(decoded))
                            continue;

                        var data = countKey.GetValue(valueName) as byte[];
                        if (data == null || data.Length < 16)
                            continue;



                        var fileTimeOffset = data.Length >= 0x44 ? 0x3C : 0x08;

                        DateTime lastRun;
                        try
                        {
                            lastRun = DateTime.FromFileTime(BitConverter.ToInt64(data, fileTimeOffset));
                        }
                        catch
                        {
                            continue;
                        }

                        if (lastRun < since || lastRun > DateTime.Now.AddMinutes(5))
                            continue;

                        var exists = IsFullPath(decoded) && File.Exists(decoded);
                        var fileSize = exists ? FormatBytes(new FileInfo(decoded).Length) : null;

                        events.Add(new ActivityEvent
                        {
                            Name = Path.GetFileName(decoded.TrimEnd('\\')),
                            Type = ActivityType.Started,
                            Timestamp = lastRun,
                            Path = decoded,
                            Source = "UserAssist",
                            EvidenceLevel = EvidenceLevel.Confirmed,
                            Details = $"UserAssist entry (ROT13 decoded): {decoded}\n" +
                                      $"Last launch: {lastRun:yyyy-MM-dd HH:mm:ss}\n" +
                                      $"Registry area: {subKeyName}\\Count\n\n" +
                                      "Note: UserAssist records programs launched via the Windows shell " +
                                      "(Explorer, Run dialog, shortcuts). Launches from other " +
                                      "processes or the command line are not captured here.",
                            FileExists = exists,
                            FileSize = fileSize
                        });
                    }
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private static string Rot13(string input)
    {
        var chars = input.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var c = chars[i];
            if (c >= 'a' && c <= 'z')
                chars[i] = (char)('a' + (c - 'a' + 13) % 26);
            else if (c >= 'A' && c <= 'Z')
                chars[i] = (char)('A' + (c - 'A' + 13) % 26);
        }
        return new string(chars);
    }

    private static bool LooksLikeProgramEntry(string decoded)
    {
        if (string.IsNullOrWhiteSpace(decoded) || decoded.Length > 500)
            return false;


        var hasPathSeparator = decoded.Contains('\\') || decoded.Contains('/');
        var hasExecutableExtension = ExecutableExtensions.Contains(Path.GetExtension(decoded));

        return hasPathSeparator || hasExecutableExtension;
    }

    private static bool IsFullPath(string path)
    {
        return path.Length >= 3 &&
               ((path[1] == ':' && path[2] == '\\') || path.StartsWith("\\\\", StringComparison.Ordinal));
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
    }
}
