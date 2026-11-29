using RoCheck.Core.Activities;
using System.Diagnostics;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace RoCheck.Core.Activities.Sources;

public class SrumActivitySource : IActivitySource
{
    public string Name => "SRUM";
    public string Description => "App usage times from System Resource Usage Monitor (SRUDB.dat)";

    public bool IsAvailable => true;

    private const string PythonScript = @"
import pyesedb
import os
import struct
import sys
import json
from datetime import datetime, timedelta

def get_i32(record, col):
    try:
        raw = record.get_value_data(col)
        if raw and len(raw) >= 4:
            return struct.unpack('<i', raw[:4])[0]
    except: pass
    return 0

def get_i64(record, col):
    try:
        raw = record.get_value_data(col)
        if raw and len(raw) >= 8:
            return struct.unpack('<q', raw[:8])[0]
    except: pass
    return 0

def get_double(record, col):
    try:
        raw = record.get_value_data(col)
        if raw and len(raw) >= 8:
            return struct.unpack('<d', raw[:8])[0]
    except: pass
    return 0.0

def ole_to_dt(ole):
    if ole and ole > 0:
        return datetime(1899, 12, 30) + timedelta(days=ole)
    return None

def filetime_to_dt(ft):
    if ft and ft > 0:
        try:
            return datetime(1601, 1, 1) + timedelta(microseconds=ft/10)
        except:
            return None
    return None

def parse_srum_name(raw):
    if not raw: return ''
    if raw.startswith('!!'):
        parts = raw.split('!')
        # Format: !!<name>!<date>!<hash>![<service>]
        # parts[0]='', parts[1]='', parts[2]=name, parts[3]=date, parts[4]=hash, parts[5]=service
        if len(parts) >= 3:
            return parts[2].strip('[]')
    if len(raw) <= 5 and raw[0] == 'C' and raw[1:].isdigit():
        return ''
    return raw

db_path = sys.argv[1]
since_str = sys.argv[2]

db = pyesedb.file()
db.open(db_path)

# Build AppId map
table = db.get_table_by_name('SruDbIdMapTable')
app_map = {}
for i in range(table.number_of_records):
    record = table.get_record(i)
    try:
        id_type = get_i32(record, 0)
        id_index = get_i32(record, 1)
        id_blob = record.get_value_data(2)
        if id_blob and len(id_blob) > 0 and id_type in [0, 1, 2]:
            try:
                path = id_blob.decode('utf-16-le').rstrip('\x00')
            except:
                try:
                    path = id_blob.decode('utf-8').rstrip('\x00')
                except:
                    continue
            name = parse_srum_name(path)
            if name:
                app_map[id_index] = name
    except:
        pass

# Read AppUsage table
table = db.get_table_by_name('{5C8CF1C7-7257-4F13-B223-970EF5939312}')
events = []

for i in range(table.number_of_records):
    record = table.get_record(i)
    try:
        auto_inc = get_i32(record, 0)
        ts_ole = get_double(record, 1)
        app_id = get_i32(record, 2)
        user_id = get_i32(record, 3)
        flags = get_i32(record, 4)
        end_ft = get_i64(record, 5)
        dur_ms = get_i32(record, 6)
        span_ms = get_i32(record, 7)
        tl_end = get_i32(record, 8)
        in_focus = get_i64(record, 9)

        ts_dt = ole_to_dt(ts_ole)
        end_dt = filetime_to_dt(end_ft)

        if not ts_dt or not end_dt:
            continue

        # Filter by since
        if ts_dt < datetime.fromisoformat(since_str):
            continue

        app_name = app_map.get(app_id, '')
        if not app_name:
            continue

        # Only .exe files
        if not app_name.lower().endswith('.exe'):
            continue

        # Filter system processes
        event_name = os.path.basename(app_name)
        system_procs = {'svchost.exe', 'csrss.exe', 'smss.exe', 'wininit.exe', 'services.exe', 'lsass.exe', 'winlogon.exe', 'dwm.exe', 'fontdrvhost.exe', 'sihost.exe', 'taskhostw.exe', 'runtimebroker.exe', 'searchhost.exe', 'searchindexer.exe', 'spoolsv.exe', 'dashost.exe', 'conhost.exe', 'dllhost.exe', 'wudfhost.exe', 'audiodg.exe', 'msmpeng.exe', 'nissrv.exe', 'securityhealthservice.exe', 'vmcompute.exe', 'vmwp.exe', 'vmmem.exe'}

        if event_name.lower() in system_procs:
            continue

        # Calculate start time
        start_dt = end_dt - timedelta(milliseconds=dur_ms) if dur_ms > 0 else end_dt

        events.append({
            'name': event_name,
            'timestamp': start_dt.isoformat(),
            'end_timestamp': end_dt.isoformat(),
            'path': app_name,
            'duration_ms': dur_ms,
            'app_id': app_id
        })
    except:
        pass

db.close()

# Output JSON
print(json.dumps(events))
";

    public async Task<List<ActivityEvent>> CollectAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        var events = new List<ActivityEvent>();
        var logPath = Path.Combine(Path.GetTempPath(), "rocheck_srum_debug.txt");

        void Log(string msg)
        {
            try { File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss.fff}] {msg}\n"); } catch { }
        }

        Log("=== SRUM CollectAsync started ===");
        Log($"IsAdmin: {IsAdmin()}");

        if (!IsAdmin())
        {
            Log("Not admin - skipping SRUM");
            return events;
        }


        var pythonPath = FindPython();
        if (pythonPath == null)
        {
            Log("Python not found");
            return events;
        }
        Log($"Python found: {pythonPath}");

        await Task.Run(() =>
        {
            try
            {
                var srumPath = @"C:\Windows\System32\sru\SRUDB.dat";
                Log($"SRUM path: {srumPath}, exists: {File.Exists(srumPath)}");

                if (!File.Exists(srumPath))
                    return;


                var tempDbPath = Path.Combine(Path.GetTempPath(), $"SRUDB_{Guid.NewGuid():N}.dat");
                var tempScriptPath = Path.Combine(Path.GetTempPath(), $"srum_extract_{Guid.NewGuid():N}.py");

                try
                {
                    File.Copy(srumPath, tempDbPath, true);
                    Log($"Copied SRUDB.dat to {tempDbPath}");


                    File.WriteAllText(tempScriptPath, PythonScript);
                    Log($"Python script written to {tempScriptPath}");


                    var psi = new ProcessStartInfo
                    {
                        FileName = pythonPath,
                        Arguments = $"\"{tempScriptPath}\" \"{tempDbPath}\" \"{since:yyyy-MM-ddTHH:mm:ss}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WorkingDirectory = pythonPath.Contains("python-runtime")
                            ? Path.GetDirectoryName(pythonPath)
                            : null
                    };

                    using var process = Process.Start(psi);
                    if (process == null)
                    {
                        Log("Failed to start Python process");
                        return;
                    }

                    var stdout = process.StandardOutput.ReadToEnd();
                    var stderr = process.StandardError.ReadToEnd();
                    process.WaitForExit(60000);

                    if (process.ExitCode != 0)
                    {
                        Log($"Python script failed: {stderr}");
                        return;
                    }

                    Log($"Python output length: {stdout.Length}");


                    var jsonEvents = JsonSerializer.Deserialize<List<SrumEvent>>(stdout);
                    if (jsonEvents == null)
                    {
                        Log("Failed to parse JSON output");
                        return;
                    }

                    Log($"Parsed {jsonEvents.Count} events from Python");

                    foreach (var evt in jsonEvents)
                    {
                        if (DateTime.TryParse(evt.Timestamp, out var startTime) &&
                            DateTime.TryParse(evt.EndTimestamp, out var endTime))
                        {
                            events.Add(new ActivityEvent
                            {
                                Name = evt.Name,
                                Type = ActivityType.Started,
                                Timestamp = startTime,
                                EndTimestamp = endTime,
                                Path = evt.Path,
                                Source = "SRUM",
                                EvidenceLevel = EvidenceLevel.Confirmed,
                                Details = $"Duration: {evt.DurationMs}ms | AppId: {evt.AppId}"
                            });
                        }
                    }

                    Log($"Added {events.Count} events");
                }
                finally
                {
                    try { File.Delete(tempDbPath); } catch { }
                    try { File.Delete(tempScriptPath); } catch { }
                }
            }
            catch (Exception ex)
            {
                Log($"Error: {ex.GetType().Name}: {ex.Message}");
                Log(ex.StackTrace ?? "No stack trace");
            }
        }, cancellationToken);

        Log($"=== SRUM CollectAsync finished, events: {events.Count} ===");
        return events;
    }

    private class SrumEvent
    {
        [System.Text.Json.Serialization.JsonPropertyName("name")]
        public string Name { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("timestamp")]
        public string Timestamp { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("end_timestamp")]
        public string EndTimestamp { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("path")]
        public string Path { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("duration_ms")]
        public int DurationMs { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("app_id")]
        public int AppId { get; set; }
    }

    private static string? FindPython()
    {

        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        var bundledPython = Path.Combine(appDir, "python-runtime", "python.exe");
        if (File.Exists(bundledPython))
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = bundledPython,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.Combine(appDir, "python-runtime")
                };

                using var process = Process.Start(psi);
                if (process != null)
                {
                    process.WaitForExit(5000);
                    if (process.ExitCode == 0)
                        return bundledPython;
                }
            }
            catch { }
        }


        var paths = new[]
        {
            "python",
            "python3",
            @"C:\Python312\python.exe",
            @"C:\Python311\python.exe",
            @"C:\Python310\python.exe",
            @"C:\Users\mansc\AppData\Local\Programs\Python\Python312\python.exe",
            @"C:\Users\mansc\AppData\Local\Programs\Python\Python311\python.exe",
            @"C:\Users\mansc\AppData\Local\Programs\Python\Python310\python.exe"
        };

        foreach (var path in paths)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process != null)
                {
                    process.WaitForExit(5000);
                    if (process.ExitCode == 0)
                        return path;
                }
            }
            catch { }
        }

        return null;
    }

    private static bool IsAdmin()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
