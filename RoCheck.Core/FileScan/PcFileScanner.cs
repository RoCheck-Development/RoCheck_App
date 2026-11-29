using System.IO;

namespace RoCheck.Core.FileScan;

public class PcFileScanResult
{
    public DateTime ScanStartTime { get; init; }
    public DateTime ScanEndTime { get; set; }
    public List<FileEntry> Entries { get; set; } = new();
    public int DrivesScanned { get; set; }
    public int InaccessibleDirectories { get; set; }
    public long DurationMs { get; set; }
    public string? Limitations { get; set; }
}

public class PcFileScanner
{
    public event Action<string>? StatusChanged;
    public event Action<int>? ProgressChanged;

    public async Task<PcFileScanResult> ScanAsync(CancellationToken cancellationToken = default)
    {
        var result = new PcFileScanResult { ScanStartTime = DateTime.Now };
        var entries = new List<FileEntry>();

        var drives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .ToList();

        StatusChanged?.Invoke($"Scanning {drives.Count} drive(s)...");

        foreach (var drive in drives)
        {
            cancellationToken.ThrowIfCancellationRequested();
            StatusChanged?.Invoke($"Scanning {drive.Name} ({drive.VolumeLabel})...");

            await Task.Run(() =>
                EnumerateDrive(drive, entries, result, cancellationToken),
                cancellationToken);

            result.DrivesScanned++;
        }

        result.Entries = entries;
        result.ScanEndTime = DateTime.Now;
        result.DurationMs = (long)(result.ScanEndTime - result.ScanStartTime).TotalMilliseconds;
        result.Limitations =
            "File names and metadata only - file contents are not read.\n" +
            "Directories without read permission are skipped and counted as inaccessible.\n" +
            "Reparse points (junctions/symlinks) are not followed to avoid loops.";

        StatusChanged?.Invoke($"File scan complete: {entries.Count:N0} entries found");

        return result;
    }

    private void EnumerateDrive(DriveInfo drive, List<FileEntry> entries,
        PcFileScanResult result, CancellationToken cancellationToken)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            MatchCasing = MatchCasing.PlatformDefault,
            ReturnSpecialDirectories = false
        };

        var stack = new Stack<string>();
        stack.Push(drive.RootDirectory.FullName);

        var sinceLastCancelCheck = 0;
        var lastReport = DateTime.MinValue;

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var dir = stack.Pop();

            IEnumerable<FileSystemInfo> items;
            try
            {
                items = new DirectoryInfo(dir).EnumerateFileSystemInfos("*", options);
            }
            catch
            {
                result.InaccessibleDirectories++;
                continue;
            }

            foreach (var item in items)
            {
                if ((++sinceLastCancelCheck & 0xFFF) == 0)
                    cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (item is DirectoryInfo di)
                    {
                        if (di.Attributes.HasFlag(FileAttributes.ReparsePoint))
                            continue;

                        entries.Add(CreateEntry(di, isDirectory: true, drive.Name));
                        stack.Push(di.FullName);
                    }
                    else if (item is FileInfo fi)
                    {
                        entries.Add(CreateEntry(fi, isDirectory: false, drive.Name));
                    }
                }
                catch
                {

                }
            }


            var now = DateTime.UtcNow;
            if ((now - lastReport).TotalSeconds >= 2)
            {
                lastReport = now;
                ProgressChanged?.Invoke(entries.Count);
            }
        }

        ProgressChanged?.Invoke(entries.Count);
    }

    private static FileEntry CreateEntry(FileSystemInfo info, bool isDirectory, string driveName)
    {
        return new FileEntry
        {
            FullPath = info.FullName,
            Name = info.Name,
            Extension = isDirectory ? string.Empty : info.Extension,
            IsDirectory = isDirectory,
            SizeBytes = isDirectory ? -1 : ((FileInfo)info).Length,
            Created = info.CreationTime,
            Modified = info.LastWriteTime,
            Accessed = info.LastAccessTime,
            Attributes = info.Attributes,
            DriveName = driveName
        };
    }
}
