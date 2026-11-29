using RoCheck.Core.Activities;
using System.Runtime.InteropServices;

namespace RoCheck.Core.Activities.Sources;

public class RecentFilesActivitySource : IActivitySource
{
    public string Name => "Recent Items";
    public string Description => "Recently opened files from Windows Recent folder and Jump Lists";

    public bool IsAvailable => Directory.Exists(GetRecentPath());

    private string GetRecentPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Recent");

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();
        var recentPath = GetRecentPath();

        await Task.Run(() =>
        {
            try
            {

                foreach (var lnkFile in Directory.EnumerateFiles(recentPath, "*.lnk", SearchOption.TopDirectoryOnly))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var fileInfo = new FileInfo(lnkFile);
                    if (fileInfo.LastWriteTime < since)
                        continue;

                    var targetPath = TryResolveLnkTarget(lnkFile);
                    var displayName = Path.GetFileNameWithoutExtension(lnkFile);


                    if (string.IsNullOrEmpty(targetPath))
                        continue;

                    events.Add(new ActivityEvent
                    {
                        Name = Path.GetFileName(targetPath),


                        Type = ActivityType.Other,
                        Timestamp = fileInfo.LastWriteTime,
                        Path = targetPath,
                        Source = "Recent Items",
                        EvidenceLevel = EvidenceLevel.Indirect,
                        Details = $"Recent-access shortcut: {displayName}\nTarget: {targetPath}\nShortcut modified: {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}\n\nNote: A .lnk entry means the file was recently opened or accessed by the shell. It is NOT proof that the program was executed.",
                        FileExists = File.Exists(targetPath),
                        FileSize = File.Exists(targetPath) ? new FileInfo(targetPath).Length.ToString() : null
                    });
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private string? TryResolveLnkTarget(string lnkPath)
    {
        try
        {

            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                return null;

            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(lnkPath);
            return shortcut.TargetPath as string;
        }
        catch
        {
            return null;
        }
    }
}
