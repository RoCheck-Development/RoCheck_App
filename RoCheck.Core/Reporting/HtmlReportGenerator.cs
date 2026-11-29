using RoCheck.Core.Models;

namespace RoCheck.Core.Reporting;

public class HtmlReportGenerator : IReportGenerator
{
    public async Task<string> GenerateHtmlReportAsync(ScanReport report)
    {
        await Task.CompletedTask;

        var severityColors = new Dictionary<string, string>
        {
            ["Unremarkable"] = "#4CAF50",
            ["Hint"] = "#FF9800",
            ["Suspicious"] = "#FF5722",
            ["Confirmed"] = "#F44336",
            ["Incomplete"] = "#9E9E9E"
        };

        var severityLabels = new Dictionary<string, string>
        {
            ["Unremarkable"] = "Unremarkable",
            ["Hint"] = "Hint",
            ["Suspicious"] = "Suspicious",
            ["Confirmed"] = "Confirmed Hit",
            ["Incomplete"] = "Incomplete"
        };

        var html = $@"
<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>RoCheck Scan Report</title>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background-color: #1a1a2e;
            color: #ffffff;
            margin: 0;
            padding: 20px;
            line-height: 1.6;
        }}
        .container {{
            max-width: 1200px;
            margin: 0 auto;
            background-color: #16213e;
            padding: 30px;
            border-radius: 8px;
            box-shadow: 0 4px 6px rgba(0, 0, 0, 0.3);
        }}
        h1 {{
            color: #00d4ff;
            border-bottom: 2px solid #00d4ff;
            padding-bottom: 10px;
        }}
        h2 {{
            color: #00d4ff;
            margin-top: 30px;
        }}
        .header-info {{
            background-color: #0f3460;
            padding: 15px;
            border-radius: 5px;
            margin: 20px 0;
        }}
        .header-info p {{
            margin: 5px 0;
        }}
        .finding {{
            background-color: #0f3460;
            padding: 15px;
            margin: 10px 0;
            border-radius: 5px;
            border-left: 4px solid #00d4ff;
        }}
        .finding.verified {{
            border-left-color: #F44336;
        }}
        .finding.suspicious {{
            border-left-color: #FF5722;
        }}
        .finding.hint {{
            border-left-color: #FF9800;
        }}
        .finding.unremarkable {{
            border-left-color: #4CAF50;
        }}
        .finding.incomplete {{
            border-left-color: #9E9E9E;
        }}
        .severity-badge {{
            display: inline-block;
            padding: 4px 12px;
            border-radius: 4px;
            font-size: 12px;
            font-weight: bold;
            color: white;
            margin-bottom: 10px;
        }}
        .hash {{
            font-family: 'Courier New', monospace;
            background-color: #1a1a2e;
            padding: 8px;
            border-radius: 4px;
            font-size: 12px;
            word-break: break-all;
        }}
        .limitations {{
            background-color: #2d2d44;
            padding: 15px;
            border-radius: 5px;
            margin-top: 20px;
            font-style: italic;
        }}
        .footer {{
            margin-top: 30px;
            padding-top: 20px;
            border-top: 1px solid #00d4ff;
            font-size: 12px;
            color: #888;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <h1>RoCheck Scan Report</h1>

        <div class='header-info'>
            <p><strong>RoCheck Version:</strong> {report.RoCheckVersion}</p>
            <p><strong>Scan Start:</strong> {report.StartTime:yyyy-MM-dd HH:mm:ss} UTC</p>
            <p><strong>Scan End:</strong> {report.EndTime:yyyy-MM-dd HH:mm:ss} UTC</p>
            <p><strong>Duration:</strong> {(report.EndTime - report.StartTime).TotalSeconds:F2} seconds</p>
            <p><strong>Windows Version:</strong> {report.WindowsVersion ?? "Unknown"}</p>
            <p><strong>Roblox Version:</strong> {report.RobloxVersion ?? "Not determined"}</p>
        </div>

        <h2>Overall Assessment</h2>
        <div class='finding'>
            <p>{report.OverallAssessment}</p>
        </div>

        <h2>Successfully Completed Checks</h2>
        <ul>
            {string.Join("\n            ", report.CompletedChecks.Select(c => $"<li>{c}</li>"))}
        </ul>

        {(report.SkippedChecks.Count > 0 ? $@"
        <h2>Skipped or Incomplete Checks</h2>
        <ul>
            {string.Join("\n            ", report.SkippedChecks.Select(c => $"<li>{c}</li>"))}
        </ul>
        " : "")}

        <h2>Individual Findings ({report.Findings.Count})</h2>
        {string.Join("\n        ", report.Findings.Select(f => $@"
        <div class='finding {f.Severity.ToString().ToLowerInvariant()}'>
            <span class='severity-badge' style='background-color: {severityColors[f.Severity.ToString()]};'>
                {severityLabels[f.Severity.ToString()]}
            </span>
            <h3>{f.Name}</h3>
            <p><strong>Description:</strong> {f.Description}</p>
            {(string.IsNullOrEmpty(f.AffectedPath) ? "" : $"<p><strong>Affected Path:</strong> {f.AffectedPath}</p>")}
            <p><strong>Detection Method:</strong> {f.DetectionMethod}</p>
            <p><strong>Reasoning:</strong> {f.Reasoning}</p>
            {(string.IsNullOrEmpty(f.HashValue) ? "" : $"<p><strong>Hash:</strong></p><div class='hash'>{f.HashValue}</div>")}
            {(string.IsNullOrEmpty(f.Limitations) ? "" : $"<p><strong>Limitations:</strong> {f.Limitations}</p>")}
            {(string.IsNullOrEmpty(f.AlternativeExplanation) ? "" : $"<p><strong>Alternative Explanation:</strong> {f.AlternativeExplanation}</p>")}
            <p><strong>Scan Time:</strong> {f.ScanTime:yyyy-MM-dd HH:mm:ss} UTC</p>
        </div>
        "))}

        <div class='limitations'>
            <h2>Limitations and Notes</h2>
            <p>{report.Limitations}</p>
            <p>This report was generated locally by RoCheck. A local file alone is not cryptographic proof that a scan was complete or unmanipulated.</p>
        </div>

        <div class='footer'>
            <p>Generated by RoCheck {report.RoCheckVersion} | Report ID: {report.Id}</p>
            <p>This report contains no personal data, passwords, or private content.</p>
        </div>
    </div>
</body>
</html>";

        return html;
    }

    public async Task<byte[]> GeneratePdfReportAsync(ScanReport report)
    {
        var html = await GenerateHtmlReportAsync(report);

        var text = $@"
RoCheck Scan Report
===================

Version: {report.RoCheckVersion}
Scan Start: {report.StartTime:yyyy-MM-dd HH:mm:ss} UTC
Scan End: {report.EndTime:yyyy-MM-dd HH:mm:ss} UTC
Windows Version: {report.WindowsVersion ?? "Unknown"}

Overall Assessment:
{report.OverallAssessment}

Successfully Completed Checks:
{string.Join(", ", report.CompletedChecks)}

Findings:
{string.Join("\n\n", report.Findings.Select(f => $@"
{f.Name} ({f.Severity})
Description: {f.Description}
Detection Method: {f.DetectionMethod}
Reasoning: {f.Reasoning}
{(!string.IsNullOrEmpty(f.AffectedPath) ? $"Path: {f.AffectedPath}" : "")}
{(!string.IsNullOrEmpty(f.HashValue) ? $"Hash: {f.HashValue}" : "")}
"))}

Limitations:
{report.Limitations}
";

        return System.Text.Encoding.UTF8.GetBytes(text);
    }
}
