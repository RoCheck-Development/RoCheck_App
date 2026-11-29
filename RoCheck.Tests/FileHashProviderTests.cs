using RoCheck.Core.Utilities;
using System.IO;
using System.Text;
using Xunit;

namespace RoCheck.Tests;

public class FileHashProviderTests
{
    [Fact]
    public async Task ComputeSha256Async_ReturnsCorrectHash()
    {

        var provider = new FileHashProvider();
        var testContent = "Test content for hashing";
        var tempFile = Path.GetTempFileName();
        await File.WriteAllTextAsync(tempFile, testContent);

        try
        {

            var hash = await provider.ComputeSha256Async(tempFile);


            var expectedHash = ComputeExpectedHash(testContent);
            Assert.Equal(expectedHash, hash);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ComputeSha256Async_WithStream_ReturnsCorrectHash()
    {

        var provider = new FileHashProvider();
        var testContent = "Test content for hashing";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(testContent));


        var hash = await provider.ComputeSha256Async(stream);


        var expectedHash = ComputeExpectedHash(testContent);
        Assert.Equal(expectedHash, hash);
    }

    private string ComputeExpectedHash(string content)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = sha256.ComputeHash(bytes);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }
}
