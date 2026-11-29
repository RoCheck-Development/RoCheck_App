using RoCheck.Core.Models;
using RoCheck.Core.Scanning;
using RoCheck.Core.Utilities;

namespace RoCheck.Core.Modules;

public class RobloxIntegrityModule : IScanModule
{
    private readonly IFileHashProvider _hashProvider;
    private readonly IRobloxReferenceData _referenceData;

    public string Name => "Roblox File Integrity";
    public string Description => "Checks integrity of Roblox installation files (DISABLED - No reference data)";

    public RobloxIntegrityModule(IFileHashProvider hashProvider, IRobloxReferenceData referenceData)
    {
        _hashProvider = hashProvider;
        _referenceData = referenceData;
    }

    public async Task<Models.ScanResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {




        return new Models.ScanResult
        {
            Name = Name,
            Description = "Module disabled - No reference data available",
            Severity = FindingSeverity.Incomplete,
            DetectionMethod = "Not executed",
            Reasoning = "Roblox file integrity check requires reliable reference data (SHA-256 hashes of official Roblox files for various versions). Without this data, the module cannot work reliably.",
            Limitations = "This module is disabled until real reference data from official sources is provided. The implementation exists but is not usable without data."
        };
    }




    /*
    private async Task<List<RobloxInstallation>> FindRobloxInstallationsAsync(CancellationToken cancellationToken)
    {
        var installations = new List<RobloxInstallation>();
        var possiblePaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Roblox"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Roblox")
        };

        foreach (var basePath in possiblePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Directory.Exists(basePath))
            {
                var installation = new RobloxInstallation
                {
                    InstallPath = basePath,
                    Version = "Unknown",
                    Type = "Player"
                };

                await CollectRobloxFilesAsync(installation, cancellationToken);
                installations.Add(installation);
            }
        }

        return installations;
    }

    private async Task CollectRobloxFilesAsync(RobloxInstallation installation, CancellationToken cancellationToken)
    {
        var extensions = new[] { ".exe", ".dll" };

        foreach (var dir in Directory.EnumerateDirectories(installation.InstallPath, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var file in Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly))
            {
                if (extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                {
                    try
                    {
                        var hash = await _hashProvider.ComputeSha256Async(file);
                        var fileInfo = new FileInfo(file);

                        installation.Files.Add(new RobloxFile
                        {
                            Path = file,
                            Hash = hash,
                            Size = fileInfo.Length,
                            LastModified = fileInfo.LastWriteTimeUtc
                        });
                    }
                    catch
                    {

                    }
                }
            }
        }
    }

    private async Task<Models.ScanResult> CheckInstallationIntegrityAsync(RobloxInstallation installation, CancellationToken cancellationToken)
    {
        var referenceHashes = await _referenceData.GetReferenceHashesForVersionAsync(installation.Version);
        var modifiedFiles = new List<string>();
        var unexpectedFiles = new List<string>();

        foreach (var file in installation.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (referenceHashes.TryGetValue(file.Path, out var expectedHash))
            {
                if (file.Hash != expectedHash)
                {
                    modifiedFiles.Add(file.Path);
                }
            }
            else
            {
                unexpectedFiles.Add(file.Path);
            }
        }

        var severity = FindingSeverity.Unremarkable;
        var reasoning = "All files match reference values";

        if (modifiedFiles.Count > 0)
        {
            severity = FindingSeverity.Suspicious;
            reasoning = $"{modifiedFiles.Count} file(s) deviate from reference values";
        }
        else if (unexpectedFiles.Count > 0)
        {
            severity = FindingSeverity.Hint;
            reasoning = $"{unexpectedFiles.Count} unexpected file(s) found";
        }

        return new Models.ScanResult
        {
            Name = Name,
            Description = $"Check: {installation.InstallPath}",
            AffectedPath = installation.InstallPath,
            Severity = severity,
            DetectionMethod = "SHA-256 hash comparison",
            Reasoning = reasoning,
            Limitations = "Reference data may be incomplete for the installed version"
        };
    }
    */
}

public interface IRobloxReferenceData
{
    Task<Dictionary<string, string>> GetReferenceHashesForVersionAsync(string version);
}

public class RobloxReferenceData : IRobloxReferenceData
{
    public Task<Dictionary<string, string>> GetReferenceHashesForVersionAsync(string version)
    {



        return Task.FromResult(new Dictionary<string, string>());
    }
}
