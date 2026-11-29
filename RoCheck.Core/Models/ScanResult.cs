namespace RoCheck.Core.Models;

public enum FindingSeverity
{
    Unremarkable,
    Hint,
    Suspicious,
    Confirmed,
    Incomplete
}

public class ScanResult
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? AffectedPath { get; set; }
    public DateTime ScanTime { get; init; } = DateTime.UtcNow;
    public string DetectionMethod { get; set; } = string.Empty;
    public FindingSeverity Severity { get; set; }
    public string Reasoning { get; set; } = string.Empty;
    public string? Limitations { get; set; }
    public string? AlternativeExplanation { get; set; }
    public string? HashValue { get; set; }
}

public class ScanReport
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string RoCheckVersion { get; set; } = "1.0.0";
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; set; }
    public string? WindowsVersion { get; set; }
    public string? RobloxVersion { get; set; }
    public List<ScanResult> Findings { get; set; } = new();
    public List<string> CompletedChecks { get; set; } = new();
    public List<string> SkippedChecks { get; set; } = new();
    public string OverallAssessment { get; set; } = string.Empty;
    public string Limitations { get; set; } = string.Empty;
}
