using System.Security.Cryptography;
using System.Text;

namespace RoCheck.Core.Utilities;

public class FileHashProvider : IFileHashProvider
{
    public async Task<string> ComputeSha256Async(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return await ComputeSha256Async(stream);
    }

    public async Task<string> ComputeSha256Async(Stream stream)
    {
        using var sha256 = SHA256.Create();
        var bytes = await sha256.ComputeHashAsync(stream);
        return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
    }
}
