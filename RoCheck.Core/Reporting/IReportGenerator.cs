using RoCheck.Core.Models;

namespace RoCheck.Core.Reporting;

public interface IReportGenerator
{
    Task<string> GenerateHtmlReportAsync(ScanReport report);
    Task<byte[]> GeneratePdfReportAsync(ScanReport report);
}
