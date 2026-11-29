using RoCheck.Core.Activities;

namespace RoCheck.Core.Activities.Sources;

public class DownloadsFolderActivitySource : IActivitySource
{
    public string Name => "Downloads & Desktop";
    public string Description => "Recently downloaded or created files in user folders";

    public bool IsAvailable => true;

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();

        var searchPaths = new List<string>();
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);


        var downloadsPath = Path.Combine(userProfile, "Downloads");
        if (Directory.Exists(downloadsPath))
            searchPaths.Add(downloadsPath);


        var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        if (Directory.Exists(desktopPath))
            searchPaths.Add(desktopPath);


        var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (Directory.Exists(documentsPath))
            searchPaths.Add(documentsPath);

        var executableExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".msi", ".bat", ".cmd", ".ps1", ".vbs", ".jar", ".scr", ".pif", ".com"
        };

        await Task.Run(() =>
        {
            foreach (var searchPath in searchPaths)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var isDownloadsFolder = searchPath.EndsWith("Downloads", StringComparison.OrdinalIgnoreCase);

                try
                {
                    foreach (var file in Directory.EnumerateFiles(searchPath, "*.*", SearchOption.AllDirectories))
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var extension = Path.GetExtension(file);
                        if (!executableExtensions.Contains(extension))
                            continue;

                        var fileInfo = new FileInfo(file);


                        var isRecentCreation = fileInfo.CreationTime >= since;
                        var isRecentModification = fileInfo.LastWriteTime >= since;

                        if (!isRecentCreation && !isRecentModification)
                            continue;



                        var type = isDownloadsFolder && isRecentCreation
                            ? ActivityType.Downloaded
                            : ActivityType.Other;

                        var timestamp = isRecentCreation ? fileInfo.CreationTime : fileInfo.LastWriteTime;

                        events.Add(new ActivityEvent
                        {
                            Name = fileInfo.Name,
                            Type = type,
                            Timestamp = timestamp,
                            Path = file,
                            Source = "File System Scan",
                            EvidenceLevel = EvidenceLevel.Indirect,
                            Details = $"Created: {fileInfo.CreationTime:yyyy-MM-dd HH:mm:ss}\nModified: {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}\nSize: {FormatBytes(fileInfo.Length)}\n\nNote: File-system timestamps show when the file appeared or changed, not how it got there.",
                            FileExists = true,
                            FileSize = FormatBytes(fileInfo.Length)
                        });
                    }
                }
                catch (Exception)
                {

                }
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
