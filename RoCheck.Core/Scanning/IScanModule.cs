using RoCheck.Core.Models;

namespace RoCheck.Core.Scanning;

public interface IScanModule
{
    string Name { get; }
    string Description { get; }
    Task<ScanResult> ExecuteAsync(CancellationToken cancellationToken = default);
}
