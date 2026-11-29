using RoCheck.Core.Utilities;
using Xunit;

namespace RoCheck.Tests;

public class WindowsInfoProviderTests
{
    [Fact]
    public async Task GetWindowsVersionAsync_ReturnsVersionString()
    {

        var provider = new WindowsInfoProvider();


        var version = await provider.GetWindowsVersionAsync();


        Assert.NotNull(version);
        Assert.NotEmpty(version);
    }

    [Fact]
    public async Task GetEnvironmentInfoAsync_ReturnsExpectedKeys()
    {

        var provider = new WindowsInfoProvider();


        var info = await provider.GetEnvironmentInfoAsync();


        Assert.NotNull(info);
        Assert.True(info.ContainsKey("MachineName"));
        Assert.True(info.ContainsKey("OSVersion"));
        Assert.True(info.ContainsKey("ProcessorCount"));
        Assert.True(info.ContainsKey("Is64Bit"));
    }
}
