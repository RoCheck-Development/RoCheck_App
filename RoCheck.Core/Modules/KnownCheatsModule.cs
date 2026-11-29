using RoCheck.Core.Models;
using RoCheck.Core.Scanning;
using RoCheck.Core.Utilities;

namespace RoCheck.Core.Modules;

public class KnownCheatsModule : IScanModule
{
    private readonly IFileHashProvider _hashProvider;
    private readonly ICheatSignatureDatabase _signatureDatabase;

    public string Name => "Known Cheat Tools";
    public string Description => "Searches for known Roblox exploit and injector tools";

    public KnownCheatsModule(IFileHashProvider hashProvider, ICheatSignatureDatabase signatureDatabase)
    {
        _hashProvider = hashProvider;
        _signatureDatabase = signatureDatabase;
    }

    public async Task<Models.ScanResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var signatures = await _signatureDatabase.LoadSignaturesAsync(cancellationToken);
        var findings = new List<Models.ScanResult>();


        var searchPaths = GetSearchPaths();

        foreach (var searchPath in searchPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Directory.Exists(searchPath))
                continue;

            var pathFindings = await ScanDirectoryAsync(searchPath, signatures, cancellationToken);
            findings.AddRange(pathFindings);
        }

        if (findings.Count == 0)
        {
            return new Models.ScanResult
            {
                Name = Name,
                Description = "No known cheat tools found",
                Severity = FindingSeverity.Unremarkable,
                DetectionMethod = "Signature database match",
                Reasoning = "Search in typical directories found no matches in the signature database",
                Limitations = "Only known signatures are detected. Unknown or newly developed tools are not found. A negative result does not mean no cheats are present."
            };
        }


        var mostSevere = findings.OrderByDescending(f => f.Severity).First();
        mostSevere.Name = Name;
        mostSevere.Description = $"{findings.Count} match(es) in signature database";

        return mostSevere;
    }

    private async Task<List<Models.ScanResult>> ScanDirectoryAsync(string directory, List<CheatSignature> signatures, CancellationToken cancellationToken)
    {
        var findings = new List<Models.ScanResult>();

        foreach (var file in Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var fileName = Path.GetFileName(file);
                var match = signatures.FirstOrDefault(s =>
                    s.KnownHashes.Any() ||
                    s.KnownPaths.Any(p => file.Contains(p, StringComparison.OrdinalIgnoreCase)) ||
                    s.FilePatterns.Any(p => MatchesPattern(fileName, p)));

                if (match != null)
                {

                    var hash = await _hashProvider.ComputeSha256Async(file);

                    var severity = match.KnownHashes.Contains(hash)
                        ? FindingSeverity.Confirmed
                        : FindingSeverity.Hint;

                    findings.Add(new Models.ScanResult
                    {
                        Name = match.Name,
                        Description = match.Description,
                        AffectedPath = file,
                        HashValue = hash,
                        Severity = severity,
                        DetectionMethod = "Signature database",
                        Reasoning = match.KnownHashes.Contains(hash)
                            ? "File hash matches known signature"
                            : "File matches name/path pattern of known tools",
                        Limitations = "File names alone are not proof. Further investigation required."
                    });
                }
            }
            catch
            {

            }
        }

        return findings;
    }

    private List<string> GetSearchPaths()
    {

        return new List<string>
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Roaming"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86))
        };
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

public interface ICheatSignatureDatabase
{
    Task<List<CheatSignature>> LoadSignaturesAsync(CancellationToken cancellationToken = default);
}

public class CheatSignatureDatabase : ICheatSignatureDatabase
{
    public Task<List<CheatSignature>> LoadSignaturesAsync(CancellationToken cancellationToken = default)
    {



        return Task.FromResult(new List<CheatSignature>
        {

            new CheatSignature
            {
                Id = "xeno-v1",
                Name = "Xeno",
                Description = "Known Roblox Exploit Injector",
                KnownPaths = new List<string> { "Xeno", "xeno" },
                FilePatterns = new List<string> { "Xeno*.exe", "xeno*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "synapse-v3",
                Name = "Synapse X",
                Description = "Known Roblox Script Executor",
                KnownPaths = new List<string> { "Synapse", "synapse" },
                FilePatterns = new List<string> { "Synapse*.exe", "synapse*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "krnl-v5",
                Name = "KRNL",
                Description = "Free Roblox Exploit",
                KnownPaths = new List<string> { "KRNL", "krnl" },
                FilePatterns = new List<string> { "KRNL*.exe", "krnl*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "voidstrap-v1",
                Name = "Voidstrap",
                Description = "Roblox Exploit / Injector",
                KnownPaths = new List<string> { "Voidstrap", "voidstrap" },
                FilePatterns = new List<string> { "Voidstrap*.exe", "voidstrap*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "owlhub-v1",
                Name = "OWL Hub",
                Description = "Roblox Script Hub",
                KnownPaths = new List<string> { "OWL", "owl", "OwlHub" },
                FilePatterns = new List<string> { "OwlHub*.exe", "owl*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "fluxus-v1",
                Name = "Fluxus",
                Description = "Free Roblox Exploit",
                KnownPaths = new List<string> { "Fluxus", "fluxus" },
                FilePatterns = new List<string> { "Fluxus*.exe", "fluxus*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "scriptware-v1",
                Name = "Script-Ware",
                Description = "Paid Roblox Exploit",
                KnownPaths = new List<string> { "Script-Ware", "ScriptWare" },
                FilePatterns = new List<string> { "Script-Ware*.exe", "ScriptWare*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "electron-v1",
                Name = "Electron",
                Description = "Roblox Exploit",
                KnownPaths = new List<string> { "Electron", "electron" },
                FilePatterns = new List<string> { "Electron*.exe", "electron*.exe" },
                DatabaseVersion = DateTime.UtcNow
            },

            new CheatSignature
            {
                Id = "seven-v1",
                Name = "Seven",
                Description = "Roblox Exploit",
                KnownPaths = new List<string> { "Seven", "seven" },
                FilePatterns = new List<string> { "Seven*.exe", "seven*.exe" },
                DatabaseVersion = DateTime.UtcNow
            }
        });
    }
}
