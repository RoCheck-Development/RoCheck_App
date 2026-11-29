using RoCheck.Core.Models;
using RoCheck.Core.Scanning;
using RoCheck.Core.Utilities;
using System.Diagnostics;

namespace RoCheck.Core.Modules;

public class ProcessAnalysisModule : IScanModule
{
    private readonly IFileHashProvider _hashProvider;
    private readonly ICheatSignatureDatabase _signatureDatabase;

    public string Name => "Roblox Process Analysis";
    public string Description => "Examines running Roblox process for suspicious modules";

    public ProcessAnalysisModule(IFileHashProvider hashProvider, ICheatSignatureDatabase signatureDatabase)
    {
        _hashProvider = hashProvider;
        _signatureDatabase = signatureDatabase;
    }

    public async Task<Models.ScanResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var robloxProcess = FindRobloxProcess();

        if (robloxProcess == null)
        {
            return new Models.ScanResult
            {
                Name = Name,
                Description = "No running Roblox process found",
                Severity = FindingSeverity.Incomplete,
                DetectionMethod = "Process search",
                Reasoning = "Roblox is not currently running. Process analysis could not be performed.",
                Limitations = "Process analysis requires a running Roblox process."
            };
        }

        var modules = await GetLoadedModulesAsync(robloxProcess, cancellationToken);
        var suspiciousModules = await AnalyzeModulesAsync(modules, cancellationToken);

        if (suspiciousModules.Count == 0)
        {
            return new Models.ScanResult
            {
                Name = Name,
                Description = $"Roblox process found: {robloxProcess.ProcessName} (PID: {robloxProcess.Id})",
                AffectedPath = robloxProcess.MainModule?.FileName,
                Severity = FindingSeverity.Unremarkable,
                DetectionMethod = "Process module analysis",
                Reasoning = $"{modules.Count} modules loaded, no obviously suspicious components detected",
                Limitations = "User-mode scanner cannot detect kernel-level injection"
            };
        }

        return new Models.ScanResult
        {
            Name = Name,
            Description = $"{suspiciousModules.Count} suspicious module(s) found in Roblox process",
            AffectedPath = robloxProcess.MainModule?.FileName,
            Severity = FindingSeverity.Suspicious,
            DetectionMethod = "Process module analysis",
            Reasoning = "Loaded modules match patterns of known cheat tools or injectors",
            Limitations = "Some legitimate software (overlays, etc.) may be incorrectly flagged as suspicious"
        };
    }

    private Process? FindRobloxProcess()
    {
        var processes = Process.GetProcessesByName("RobloxPlayerBeta");
        if (processes.Length > 0)
            return processes[0];

        processes = Process.GetProcessesByName("RobloxPlayer");
        if (processes.Length > 0)
            return processes[0];

        return null;
    }

    private async Task<List<LoadedModule>> GetLoadedModulesAsync(Process process, CancellationToken cancellationToken)
    {
        var modules = new List<LoadedModule>();

        try
        {
            foreach (ProcessModule module in process.Modules)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var hash = await _hashProvider.ComputeSha256Async(module.FileName);
                    modules.Add(new LoadedModule
                    {
                        Name = module.ModuleName,
                        Path = module.FileName,
                        Hash = hash,
                        IsSuspicious = false
                    });
                }
                catch
                {

                    modules.Add(new LoadedModule
                    {
                        Name = module.ModuleName,
                        Path = module.FileName,
                        IsSuspicious = false
                    });
                }
            }
        }
        catch
        {

        }

        return modules;
    }

    private async Task<List<LoadedModule>> AnalyzeModulesAsync(List<LoadedModule> modules, CancellationToken cancellationToken)
    {
        var signatures = await _signatureDatabase.LoadSignaturesAsync(cancellationToken);
        var suspicious = new List<LoadedModule>();

        foreach (var module in modules)
        {
            cancellationToken.ThrowIfCancellationRequested();


            var match = signatures.FirstOrDefault(s =>
                s.KnownHashes.Contains(module.Hash ?? "") ||
                s.FilePatterns.Any(p => MatchesPattern(module.Name, p)));

            if (match != null)
            {
                module.IsSuspicious = true;
                module.Reason = $"Matches signature: {match.Name}";
                suspicious.Add(module);
            }
        }

        return suspicious;
    }

    private bool MatchesPattern(string fileName, string pattern)
    {
        if (pattern.Contains("*"))
        {
            var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
                .Replace("\\*", ".*")
                .Replace("\\?", ".") + "$";
            return System.Text.RegularExpressions.Regex.IsMatch(fileName, regexPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        return fileName.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
