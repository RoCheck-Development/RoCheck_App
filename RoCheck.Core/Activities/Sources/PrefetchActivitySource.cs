using RoCheck.Core.Activities;
using System.Text;

namespace RoCheck.Core.Activities.Sources;

public class PrefetchActivitySource : IActivitySource
{
    public string Name => "Prefetch";
    public string Description => "Program executions from Windows Prefetch files";

    public bool IsAvailable => Directory.Exists(@"C:\Windows\Prefetch");

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();
        var prefetchPath = @"C:\Windows\Prefetch";

        await Task.Run(() =>
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(prefetchPath, "*.pf"))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var fileInfo = new FileInfo(file);
                    if (fileInfo.LastWriteTime < since)
                        continue;

                    var fileName = Path.GetFileNameWithoutExtension(file);

                    var appName = fileName.Split('-')[0];


                    var exePath = TryExtractExePath(file);

                    events.Add(new ActivityEvent
                    {
                        Name = appName,
                        Type = ActivityType.Started,
                        Timestamp = fileInfo.LastWriteTime,
                        Path = exePath ?? $"Prefetch: {fileName}.pf",
                        Source = "Prefetch",
                        EvidenceLevel = EvidenceLevel.Indirect,
                        Details = $"Prefetch file: {fileName}.pf\nLast execution (approx.): {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}\n\nNote: Windows updates the .pf file each time the program is launched. The timestamp approximates the last launch but is not exact.",
                        FileExists = exePath != null && File.Exists(exePath),
                        FileSize = fileInfo.Length > 0 ? $"{fileInfo.Length / 1024} KB" : null
                    });
                }
            }
            catch (UnauthorizedAccessException)
            {

            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private string? TryExtractExePath(string pfFile)
    {
        try
        {
            var bytes = File.ReadAllBytes(pfFile);
            var text = Encoding.Unicode.GetString(bytes);
            var match = System.Text.RegularExpressions.Regex.Match(text, @"[A-Z]:\\[^\x00]+?\.exe", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return match.Success ? match.Value : null;
        }
        catch
        {
            return null;
        }
    }
}
