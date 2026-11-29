namespace RoCheck.Core.Utilities;

public interface IFileHashProvider
{
    Task<string> ComputeSha256Async(string filePath);
    Task<string> ComputeSha256Async(Stream stream);
}
