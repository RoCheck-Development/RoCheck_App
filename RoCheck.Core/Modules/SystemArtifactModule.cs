using RoCheck.Core.Models;
using RoCheck.Core.Scanning;
using Microsoft.Win32;

namespace RoCheck.Core.Modules;

public class SystemArtifactModule : IScanModule
{
    private readonly ICheatSignatureDatabase _signatureDatabase;

    public string Name => "System Artifact Analysis";
    public string Description => "Searches for cheat artifacts in Registry and system areas";

    public SystemArtifactModule(ICheatSignatureDatabase signatureDatabase)
    {
        _signatureDatabase = signatureDatabase;
    }

    public async Task<Models.ScanResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var findings = new List<Models.ScanResult>();


        var autostartFindings = await CheckAutostartEntriesAsync(cancellationToken);
        findings.AddRange(autostartFindings);


        var registryFindings = await CheckRegistryForCheatPathsAsync(cancellationToken);
        findings.AddRange(registryFindings);

        if (findings.Count == 0)
        {
            return new Models.ScanResult
            {
                Name = Name,
                Description = "No suspicious system artifacts found",
                Severity = FindingSeverity.Unremarkable,
                DetectionMethod = "Registry and autostart analysis",
                Reasoning = "Registry and autostart entry check found no indications of known cheat tools",
                Limitations = "Only known artifacts are detected. Cleaned traces are not provable."
            };
        }

        var mostSevere = findings.OrderByDescending(f => f.Severity).First();
        mostSevere.Name = Name;
        mostSevere.Description = $"{findings.Count} suspicious system artifact(s) found";

        return mostSevere;
    }

    private async Task<List<Models.ScanResult>> CheckAutostartEntriesAsync(CancellationToken cancellationToken)
    {
        var findings = new List<Models.ScanResult>();
        var signatures = await _signatureDatabase.LoadSignaturesAsync(cancellationToken);

        var autostartPaths = new[]
        {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"
        };

        foreach (var basePath in autostartPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(basePath);
                if (key == null) continue;

                foreach (var valueName in key.GetValueNames())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var value = key.GetValue(valueName)?.ToString();
                    if (string.IsNullOrEmpty(value)) continue;


                    var match = signatures.FirstOrDefault(s =>
                        s.KnownPaths.Any(p => value.Contains(p, StringComparison.OrdinalIgnoreCase)));

                    if (match != null)
                    {
                        findings.Add(new Models.ScanResult
                        {
                            Name = match.Name,
                            Description = $"Autostart entry found: {valueName}",
                            AffectedPath = $@"HKLM\{basePath}\{valueName}",
                            Severity = FindingSeverity.Hint,
                            DetectionMethod = "Registry autostart analysis",
                            Reasoning = "Autostart entry matches path pattern of known cheat tools",
                            Limitations = "An autostart entry alone is not proof of active cheat usage"
                        });
                    }
                }
            }
            catch
            {

            }
        }


        var userAutostartPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        try
        {
            using var userKey = Registry.CurrentUser.OpenSubKey(userAutostartPath);
            if (userKey != null)
            {
                foreach (var valueName in userKey.GetValueNames())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var value = userKey.GetValue(valueName)?.ToString();
                    if (string.IsNullOrEmpty(value)) continue;

                    var match = signatures.FirstOrDefault(s =>
                        s.KnownPaths.Any(p => value.Contains(p, StringComparison.OrdinalIgnoreCase)));

                    if (match != null)
                    {
                        findings.Add(new Models.ScanResult
                        {
                            Name = match.Name,
                            Description = $"User autostart entry found: {valueName}",
                            AffectedPath = $@"HKCU\{userAutostartPath}\{valueName}",
                            Severity = FindingSeverity.Hint,
                            DetectionMethod = "Registry autostart analysis",
                            Reasoning = "Autostart entry matches path pattern of known cheat tools"
                        });
                    }
                }
            }
        }
        catch
        {

        }

        return findings;
    }

    private async Task<List<Models.ScanResult>> CheckRegistryForCheatPathsAsync(CancellationToken cancellationToken)
    {
        var findings = new List<Models.ScanResult>();
        var signatures = await _signatureDatabase.LoadSignaturesAsync(cancellationToken);


        var uninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        try
        {
            using var uninstallKey = Registry.LocalMachine.OpenSubKey(uninstallPath);
            if (uninstallKey != null)
            {
                foreach (var subKeyName in uninstallKey.GetSubKeyNames())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        using var subKey = uninstallKey.OpenSubKey(subKeyName);
                        if (subKey == null) continue;

                        var displayName = subKey.GetValue("DisplayName")?.ToString();
                        var installLocation = subKey.GetValue("InstallLocation")?.ToString();

                        if (string.IsNullOrEmpty(displayName)) continue;

                        var match = signatures.FirstOrDefault(s =>
                            displayName.Contains(s.Name, StringComparison.OrdinalIgnoreCase) ||
                            (installLocation != null && s.KnownPaths.Any(p => installLocation.Contains(p, StringComparison.OrdinalIgnoreCase))));

                        if (match != null)
                        {
                            findings.Add(new Models.ScanResult
                            {
                                Name = match.Name,
                                Description = $"Uninstall entry found: {displayName}",
                                AffectedPath = $@"HKLM\{uninstallPath}\{subKeyName}",
                                Severity = FindingSeverity.Hint,
                                DetectionMethod = "Registry uninstall analysis",
                                Reasoning = "Uninstall entry matches known cheat tool",
                                AlternativeExplanation = "The tool may have already been uninstalled"
                            });
                        }
                    }
                    catch
                    {

                    }
                }
            }
        }
        catch
        {

        }

        return findings;
    }
}
