namespace RoCheck.Core.Models;

public class ProcessInfo
{
    public int ProcessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public List<LoadedModule> LoadedModules { get; set; } = new();
}

public class LoadedModule
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? Hash { get; set; }
    public bool IsSuspicious { get; set; }
    public string? Reason { get; set; }
}
