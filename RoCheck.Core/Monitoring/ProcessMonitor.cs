using System.Diagnostics;
using System.Text.Json;

namespace RoCheck.Core.Monitoring;

public class ProcessMonitor : IDisposable
{
    private readonly string _logPath;
    private readonly Dictionary<int, ProcessInfo> _runningProcesses = new();
    private readonly object _lock = new();
    private Timer? _timer;
    private bool _isRunning;

    public event Action<ProcessInfo>? ProcessStarted;
    public event Action<ProcessInfo>? ProcessEnded;

    public ProcessMonitor(string? customLogPath = null)
    {
        _logPath = customLogPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RoCheck",
            "process_log.json");


        var dir = Path.GetDirectoryName(_logPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }

    public void Start()
    {
        if (_isRunning)
            return;

        _isRunning = true;


        SnapshotProcesses();


        _timer = new Timer(CheckProcesses, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
    }

    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        _timer?.Dispose();
        _timer = null;


        lock (_lock)
        {
            foreach (var proc in _runningProcesses.Values)
            {
                proc.EndTime = DateTime.Now;
                LogProcessEnd(proc);
            }
            _runningProcesses.Clear();
        }
    }

    private void CheckProcesses(object? state)
    {
        try
        {
            var currentProcesses = Process.GetProcesses();
            var currentIds = new HashSet<int>();

            foreach (var proc in currentProcesses)
            {
                try
                {
                    currentIds.Add(proc.Id);

                    if (!_runningProcesses.ContainsKey(proc.Id))
                    {

                        var info = new ProcessInfo
                        {
                            Id = proc.Id,
                            Name = proc.ProcessName,
                            Path = GetProcessPath(proc),
                            StartTime = proc.StartTime,
                            EndTime = null
                        };

                        lock (_lock)
                        {
                            _runningProcesses[proc.Id] = info;
                        }

                        LogProcessStart(info);
                        ProcessStarted?.Invoke(info);
                    }
                }
                catch
                {

                }
                finally
                {
                    proc.Dispose();
                }
            }


            var endedIds = new List<int>();
            lock (_lock)
            {
                foreach (var kvp in _runningProcesses)
                {
                    if (!currentIds.Contains(kvp.Key))
                        endedIds.Add(kvp.Key);
                }
            }

            foreach (var id in endedIds)
            {
                ProcessInfo? info;
                lock (_lock)
                {
                    if (_runningProcesses.TryGetValue(id, out info))
                    {
                        _runningProcesses.Remove(id);
                    }
                }

                if (info != null)
                {
                    info.EndTime = DateTime.Now;
                    LogProcessEnd(info);
                    ProcessEnded?.Invoke(info);
                }
            }
        }
        catch
        {

        }
    }

    private void SnapshotProcesses()
    {
        var processes = Process.GetProcesses();
        foreach (var proc in processes)
        {
            try
            {
                var info = new ProcessInfo
                {
                    Id = proc.Id,
                    Name = proc.ProcessName,
                    Path = GetProcessPath(proc),
                    StartTime = proc.StartTime,
                    EndTime = null
                };

                lock (_lock)
                {
                    _runningProcesses[proc.Id] = info;
                }

                LogProcessStart(info);
            }
            catch
            {

            }
            finally
            {
                proc.Dispose();
            }
        }
    }

    private string? GetProcessPath(Process proc)
    {
        try
        {
            return proc.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    private void LogProcessStart(ProcessInfo info)
    {
        try
        {
            var entry = new ProcessLogEntry
            {
                Id = info.Id,
                Name = info.Name,
                Path = info.Path,
                StartTime = info.StartTime,
                EndTime = null,
                Event = "Start"
            };

            AppendToLog(entry);
        }
        catch
        {

        }
    }

    private void LogProcessEnd(ProcessInfo info)
    {
        try
        {
            var entry = new ProcessLogEntry
            {
                Id = info.Id,
                Name = info.Name,
                Path = info.Path,
                StartTime = info.StartTime,
                EndTime = info.EndTime,
                Event = "End"
            };

            AppendToLog(entry);
        }
        catch
        {

        }
    }

    private void AppendToLog(ProcessLogEntry entry)
    {
        try
        {
            var json = JsonSerializer.Serialize(entry);
            File.AppendAllText(_logPath, json + Environment.NewLine);
        }
        catch
        {

        }
    }

    public List<ProcessLogEntry> ReadLog(DateTime? since = null)
    {
        var entries = new List<ProcessLogEntry>();

        if (!File.Exists(_logPath))
            return entries;

        try
        {
            var lines = File.ReadAllLines(_logPath);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var entry = JsonSerializer.Deserialize<ProcessLogEntry>(line);
                    if (entry != null)
                    {
                        if (since == null || entry.StartTime >= since)
                            entries.Add(entry);
                    }
                }
                catch
                {

                }
            }
        }
        catch
        {

        }

        return entries;
    }

    public void Dispose()
    {
        Stop();
    }
}

public class ProcessInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Path { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
}

public class ProcessLogEntry
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Path { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string Event { get; set; } = string.Empty;
}
