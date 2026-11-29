using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using RoCheck.Core.Monitoring;

namespace RoCheck.UI;

public partial class App : Application
{
    private static ProcessMonitor? _processMonitor;
    public static bool SkipSelfDelete { get; set; } = false;

    private static readonly string[] UninstallPaths =
    {
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
    };

    protected override void OnStartup(StartupEventArgs e)
    {

        _processMonitor = new ProcessMonitor();
        _processMonitor.Start();


        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\RoCheck", writable: false);
            if (key != null)
            {
                var installerPath = key.GetValue("InstallerPath") as string;
                if (!string.IsNullOrEmpty(installerPath) && File.Exists(installerPath))
                {

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c ping 127.0.0.1 -n 4 >nul & del /f /q \"{installerPath}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    });
                }

                using var keyWrite = Registry.CurrentUser.OpenSubKey(@"Software\RoCheck", writable: true);
                keyWrite?.DeleteValue("InstallerPath", throwOnMissingValue: false);
            }
        }
        catch
        {

        }
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {

        _processMonitor?.Stop();
        _processMonitor?.Dispose();
        _processMonitor = null;

#if !DEBUG

        if (!SkipSelfDelete)
        {
            SelfRemove();
        }
#endif
        base.OnExit(e);
    }

    private static void SelfRemove()
    {
        try
        {
            var productCode = FindInstalledProductCode();
            if (productCode != null)
            {

                Process.Start(new ProcessStartInfo
                {
                    FileName = "msiexec.exe",
                    Arguments = $"/x {productCode} /qn /norestart",
                    UseShellExecute = true,
                    Verb = "runas"
                });
            }
            else
            {

                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c timeout /t 1 /nobreak >nul & del /f /q \"{exePath}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    });
                }
            }
        }
        catch
        {

        }
    }

    private static string? FindInstalledProductCode()
    {
        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                foreach (var path in UninstallPaths)
                {
                    using var uninstall = baseKey.OpenSubKey(path);
                    if (uninstall == null) continue;

                    foreach (var subKeyName in uninstall.GetSubKeyNames())
                    {
                        using var key = uninstall.OpenSubKey(subKeyName);
                        var displayName = key?.GetValue("DisplayName") as string;
                        if (string.Equals(displayName, "RoCheck", StringComparison.OrdinalIgnoreCase))
                            return subKeyName;
                    }
                }
            }
        }
        return null;
    }
}
