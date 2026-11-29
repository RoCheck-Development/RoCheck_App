namespace RoCheck.Core.Utilities;

public interface IWindowsInfoProvider
{
    Task<string> GetWindowsVersionAsync();
    Task<Dictionary<string, string>> GetEnvironmentInfoAsync();
}
