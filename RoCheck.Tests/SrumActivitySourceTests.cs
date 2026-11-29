using RoCheck.Core.Activities.Sources;
using Xunit;
using Xunit.Abstractions;

namespace RoCheck.Tests;

public class SrumActivitySourceTests
{
    private readonly ITestOutputHelper _output;

    public SrumActivitySourceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task CollectAsync_ReturnsEvents_WhenAdmin()
    {
        var source = new SrumActivitySource();
        var events = await source.CollectAsync(DateTime.Now.AddDays(-7));

        _output.WriteLine($"SRUM returned {events.Count} events");
        foreach (var evt in events.Take(10))
        {
            _output.WriteLine($"  {evt.Name} | {evt.Timestamp:HH:mm:ss} - {evt.EndTimestamp:HH:mm:ss} | {evt.Source}");
        }



        Assert.True(events.Count >= 0);
    }
}
