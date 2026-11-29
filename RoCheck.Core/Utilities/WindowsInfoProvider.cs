using System.Management;

namespace RoCheck.Core.Utilities;

public class WindowsInfoProvider : IWindowsInfoProvider
{
    public async Task<string> GetWindowsVersionAsync()
    {
        return await Task.Run(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
                foreach (ManagementObject os in searcher.Get())
                {
                    return $"{os["Caption"]} {os["Version"]}";
                }
            }
            catch
            {

            }
            return Environment.OSVersion.ToString();
        });
    }

    public async Task<Dictionary<string, string>> GetEnvironmentInfoAsync()
    {
        return await Task.Run(() => new Dictionary<string, string>
        {
            ["MachineName"] = Environment.MachineName,
            ["OSVersion"] = Environment.OSVersion.ToString(),
            ["ProcessorCount"] = Environment.ProcessorCount.ToString(),
            ["Is64Bit"] = Environment.Is64BitProcess.ToString()
        });
    }
}
