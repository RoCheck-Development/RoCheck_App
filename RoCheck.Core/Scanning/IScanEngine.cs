using RoCheck.Core.Models;

namespace RoCheck.Core.Scanning;

public interface IScanEngine
{
    event Action<ScanProgress>? ProgressChanged;
    event Action<ScanResult>? FindingReported;
    Task<ScanReport> RunFullScanAsync(CancellationToken cancellationToken = default);
}

public class ScanProgress
{
    public string CurrentModule { get; set; } = string.Empty;
    public int ProgressPercentage { get; set; }
    public string Status { get; set; } = string.Empty;
}
