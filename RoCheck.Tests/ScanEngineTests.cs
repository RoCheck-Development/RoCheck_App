using RoCheck.Core.Models;
using RoCheck.Core.Modules;
using RoCheck.Core.Scanning;
using RoCheck.Core.Utilities;
using Xunit;

namespace RoCheck.Tests;

public class ScanEngineTests
{
    [Fact]
    public async Task RunFullScanAsync_GeneratesReport()
    {

        var hashProvider = new FileHashProvider();
        var windowsInfoProvider = new WindowsInfoProvider();
        var signatureDatabase = new CheatSignatureDatabase();

        var modules = new List<IScanModule>
        {
            new KnownCheatsModule(hashProvider, signatureDatabase)
        };

        var engine = new ScanEngine(modules, windowsInfoProvider);


        var report = await engine.RunFullScanAsync();


        Assert.NotNull(report);
        Assert.True(report.EndTime >= report.StartTime);
        Assert.NotNull(report.OverallAssessment);
        Assert.NotNull(report.Limitations);
    }

    [Fact]
    public async Task ProgressChanged_RaisesEvent_WhenScanProgresses()
    {

        var hashProvider = new FileHashProvider();
        var windowsInfoProvider = new WindowsInfoProvider();
        var signatureDatabase = new CheatSignatureDatabase();

        var modules = new List<IScanModule>
        {
            new KnownCheatsModule(hashProvider, signatureDatabase)
        };

        var engine = new ScanEngine(modules, windowsInfoProvider);
        var eventRaised = false;

        engine.ProgressChanged += (progress) =>
        {
            eventRaised = true;
        };


        await engine.RunFullScanAsync();


        Assert.True(eventRaised);
    }

    [Fact]
    public async Task FindingReported_RaisesEvent_ForEachModule()
    {

        var hashProvider = new FileHashProvider();
        var windowsInfoProvider = new WindowsInfoProvider();
        var signatureDatabase = new CheatSignatureDatabase();

        var modules = new List<IScanModule>
        {
            new KnownCheatsModule(hashProvider, signatureDatabase)
        };

        var engine = new ScanEngine(modules, windowsInfoProvider);
        var findingsCount = 0;

        engine.FindingReported += (finding) =>
        {
            findingsCount++;
        };


        await engine.RunFullScanAsync();


        Assert.True(findingsCount >= 1);
    }
}
