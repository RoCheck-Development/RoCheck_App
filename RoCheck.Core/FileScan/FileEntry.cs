using System.IO;

namespace RoCheck.Core.FileScan;

public class FileEntry
{
    public required string FullPath { get; init; }
    public required string Name { get; init; }
    public string Extension { get; init; } = string.Empty;
    public bool IsDirectory { get; init; }
    public long SizeBytes { get; init; } = -1;
    public DateTime Created { get; init; }
    public DateTime Modified { get; init; }
    public DateTime Accessed { get; init; }
    public FileAttributes Attributes { get; init; }
    public string DriveName { get; init; } = string.Empty;

    public string SizeDisplay => IsDirectory ? "<DIR>" : FormatSize(SizeBytes);
    public string TypeDisplay => IsDirectory ? "Folder" : "File";

    public string AttributesDisplay
    {
        get
        {
            var parts = new List<string>();
            if (Attributes.HasFlag(FileAttributes.ReadOnly)) parts.Add("ReadOnly");
            if (Attributes.HasFlag(FileAttributes.Hidden)) parts.Add("Hidden");
            if (Attributes.HasFlag(FileAttributes.System)) parts.Add("System");
            if (Attributes.HasFlag(FileAttributes.Archive)) parts.Add("Archive");
            if (Attributes.HasFlag(FileAttributes.Compressed)) parts.Add("Compressed");
            if (Attributes.HasFlag(FileAttributes.Encrypted)) parts.Add("Encrypted");
            return parts.Count == 0 ? "Normal" : string.Join(", ", parts);
        }
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 0) return "?";
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
    }
}
