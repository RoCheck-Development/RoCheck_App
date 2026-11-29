namespace RoCheck.Core.Models;

public class CheatSignature
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> KnownHashes { get; set; } = new();
    public List<string> KnownPaths { get; set; } = new();
    public List<string> FilePatterns { get; set; } = new();
    public string? MetadataPattern { get; set; }
    public DateTime DatabaseVersion { get; set; }
}
