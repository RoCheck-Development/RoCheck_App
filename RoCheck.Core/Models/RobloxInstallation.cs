namespace RoCheck.Core.Models;

public class RobloxInstallation
{
    public string InstallPath { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public List<RobloxFile> Files { get; set; } = new();
}

public class RobloxFile
{
    public string Path { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime LastModified { get; set; }
    public bool IsModified { get; set; }
    public bool IsMissing { get; set; }
    public bool IsUnexpected { get; set; }
}
