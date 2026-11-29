using RoCheck.Core.Activities;

namespace RoCheck.Core.Activities.Sources;

public class JumpListActivitySource : IActivitySource
{
    public string Name => "Jump Lists";
    public string Description => "Program activities from Windows Jump Lists (AutomaticDestinations)";

    public bool IsAvailable => Directory.Exists(GetJumpListPath());

    private string GetJumpListPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Recent", "AutomaticDestinations");

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();
        var jumpListPath = GetJumpListPath();

        await Task.Run(() =>
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(jumpListPath, "*.automaticDestinations-ms"))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var fileInfo = new FileInfo(file);
                    if (fileInfo.LastWriteTime < since)
                        continue;





                    var appId = Path.GetFileNameWithoutExtension(file);

                    events.Add(new ActivityEvent
                    {
                        Name = $"Jump List: {appId}",
                        Type = ActivityType.Other,
                        Timestamp = fileInfo.LastWriteTime,
                        Path = file,
                        Source = "Jump Lists",
                        EvidenceLevel = EvidenceLevel.Indirect,
                        Details = $"Jump List file: {appId}\nLast updated: {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}\nNote: Jump Lists contain OLE data not readable without specialized tools"
                    });
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }
}
