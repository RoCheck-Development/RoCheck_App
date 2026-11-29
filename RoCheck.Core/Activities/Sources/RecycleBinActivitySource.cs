using RoCheck.Core.Activities;

namespace RoCheck.Core.Activities.Sources;

public class RecycleBinActivitySource : IActivitySource
{
    public string Name => "Recycle Bin";
    public string Description => "Deleted files from Recycle Bin ($Recycle.Bin)";

    public bool IsAvailable => true;

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();

        await Task.Run(() =>
        {
            try
            {

                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
                {
                    var recyclePath = Path.Combine(drive.Name, "$Recycle.Bin");
                    if (!Directory.Exists(recyclePath))
                        continue;

                    foreach (var sidDir in Directory.EnumerateDirectories(recyclePath))
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        foreach (var iFile in Directory.EnumerateFiles(sidDir, "$I*"))
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            var metadata = TryParseIFile(iFile);
                            if (metadata == null)
                                continue;

                            if (metadata.Value.DeletionTime < since)
                                continue;

                            var extension = Path.GetExtension(metadata.Value.OriginalPath).ToLowerInvariant();
                            var isExecutable = extension is ".exe" or ".msi" or ".bat" or ".cmd" or ".ps1" or ".vbs" or ".dll";

                            events.Add(new ActivityEvent
                            {
                                Name = Path.GetFileName(metadata.Value.OriginalPath),
                                Type = ActivityType.Deleted,
                                Timestamp = metadata.Value.DeletionTime,
                                Path = metadata.Value.OriginalPath,
                                Source = "Recycle Bin",
                                EvidenceLevel = EvidenceLevel.Confirmed,
                                Details = $"Deleted at: {metadata.Value.DeletionTime:yyyy-MM-dd HH:mm:ss}\nOriginal path: {metadata.Value.OriginalPath}\nFile size: {metadata.Value.FileSize:N0} bytes",
                                FileExists = false,
                                FileSize = $"{metadata.Value.FileSize:N0} Bytes"
                            });
                        }
                    }
                }
            }
            catch (Exception)
            {

            }
        }, cancellationToken);

        return events;
    }

    private (DateTime DeletionTime, string OriginalPath, long FileSize)? TryParseIFile(string iFilePath)
    {
        try
        {
            var bytes = File.ReadAllBytes(iFilePath);
            if (bytes.Length < 24)
                return null;








            var version = BitConverter.ToInt64(bytes, 0);
            if (version != 2)
                return null;

            var fileSize = BitConverter.ToInt64(bytes, 8);
            var deletionTimeFileTime = BitConverter.ToInt64(bytes, 16);
            var pathLength = BitConverter.ToInt32(bytes, 24);

            if (pathLength <= 0 || pathLength > 4096)
                return null;

            var pathBytes = new byte[pathLength * 2];
            Array.Copy(bytes, 28, pathBytes, 0, Math.Min(pathLength * 2, bytes.Length - 28));
            var originalPath = System.Text.Encoding.Unicode.GetString(pathBytes).TrimEnd('\0');

            if (string.IsNullOrEmpty(originalPath))
                return null;


            var deletionTime = DateTime.FromFileTime(deletionTimeFileTime);

            return (deletionTime, originalPath, fileSize);
        }
        catch
        {
            return null;
        }
    }
}
