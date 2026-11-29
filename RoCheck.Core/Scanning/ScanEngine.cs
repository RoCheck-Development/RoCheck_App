using RoCheck.Core.Models;
using RoCheck.Core.Utilities;
using System.Diagnostics;

namespace RoCheck.Core.Scanning;

public class ScanEngine : IScanEngine
{
    private readonly List<IScanModule> _modules;
    private readonly IWindowsInfoProvider _windowsInfoProvider;

    public event Action<ScanProgress>? ProgressChanged;
    public event Action<ScanResult>? FindingReported;

    public ScanEngine(IEnumerable<IScanModule> modules, IWindowsInfoProvider windowsInfoProvider)
    {
        _modules = modules.ToList();
        _windowsInfoProvider = windowsInfoProvider;
    }

    public async Task<ScanReport> RunFullScanAsync(CancellationToken cancellationToken = default)
    {
        var report = new ScanReport
        {
            StartTime = DateTime.UtcNow,
            WindowsVersion = await _windowsInfoProvider.GetWindowsVersionAsync()
        };

        ReportProgress(0, "Initializing scan...");

        int totalModules = _modules.Count;
        for (int i = 0; i < totalModules; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var module = _modules[i];
            ReportProgress((i * 100) / totalModules, $"Running {module.Name}...");

            try
            {
                var result = await module.ExecuteAsync(cancellationToken);
                FindingReported?.Invoke(result);
                report.Findings.Add(result);
                report.CompletedChecks.Add(module.Name);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                var errorResult = new Models.ScanResult
                {
                    Name = module.Name,
                    Description = $"Error during execution: {ex.Message}",
                    Severity = FindingSeverity.Incomplete,
                    DetectionMethod = "Exception",
                    Reasoning = "The module could not be fully executed due to an error."
                };
                FindingReported?.Invoke(errorResult);
                report.Findings.Add(errorResult);
                report.SkippedChecks.Add(module.Name);
            }
        }

        report.EndTime = DateTime.UtcNow;
        report.OverallAssessment = GenerateOverallAssessment(report);
        report.Limitations = GenerateLimitationsText(report);

        ReportProgress(100, "Scan completed");

        return report;
    }

    private void ReportProgress(int percentage, string status)
    {
        ProgressChanged?.Invoke(new ScanProgress
        {
            ProgressPercentage = percentage,
            Status = status
        });
    }

    private string GenerateOverallAssessment(ScanReport report)
    {
        var confirmed = report.Findings.Count(f => f.Severity == FindingSeverity.Confirmed);
        var suspicious = report.Findings.Count(f => f.Severity == FindingSeverity.Suspicious);
        var hints = report.Findings.Count(f => f.Severity == FindingSeverity.Hint);
        var incomplete = report.Findings.Count(f => f.Severity == FindingSeverity.Incomplete);

        if (confirmed > 0)
            return $"{confirmed} confirmed hit(s) found. Further investigation required.";
        if (suspicious > 0)
            return $"{suspicious} suspicious indicator(s) found. Review recommended.";
        if (hints > 0)
            return $"{hints} hint(s) found that should be reviewed.";
        if (incomplete > 0)
            return $"Some checks were incomplete ({incomplete}). No obvious manipulations found.";
        return "No anomalies found. All checks completed successfully.";
    }

    private string GenerateLimitationsText(ScanReport report)
    {
        var limitations = new List<string>
        {
            "This scanner runs in user mode and cannot detect all kernel-level manipulations.",
            "Results are based on information available at scan time."
        };

        if (report.SkippedChecks.Count > 0)
        {
            limitations.Add($"The following checks were skipped: {string.Join(", ", report.SkippedChecks)}");
        }

        return string.Join("\n", limitations);
    }
}
