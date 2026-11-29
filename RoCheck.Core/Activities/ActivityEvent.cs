namespace RoCheck.Core.Activities;

public enum ActivityType
{
    Started,
    Downloaded,
    Deleted,
    Moved,
    Renamed,
    Other
}

public enum EvidenceLevel
{
    Confirmed,
    Indirect,
    Unknown
}

public class ActivityEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public ActivityType Type { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime? EndTimestamp { get; set; }
    public string? Path { get; set; }
    public string Source { get; set; } = string.Empty;
    public EvidenceLevel EvidenceLevel { get; set; }
    public string? Details { get; set; }
    public string? Hash { get; set; }
    public bool FileExists { get; set; }
    public string? FileSize { get; set; }

    public string DedupKey => $"{Type}|{Path ?? Name}|{Timestamp:yyyyMMddHHmm}";

    public string DurationText
    {
        get
        {
            if (EndTimestamp.HasValue && EndTimestamp.Value > Timestamp)
                return $"{Timestamp:HH:mm:ss} - {EndTimestamp.Value:HH:mm:ss}";
            if (EndTimestamp.HasValue && EndTimestamp.Value == Timestamp)
                return $"{Timestamp:HH:mm:ss} - running";
            return $"{Timestamp:HH:mm:ss} - unknown";
        }
    }
}

public class ActivityScanResult
{
    public DateTime ScanStartTime { get; init; }
    public DateTime ScanEndTime { get; set; }
    public DateTime TimeRangeStart { get; set; }
    public DateTime TimeRangeEnd { get; set; }
    public List<ActivityEvent> Events { get; set; } = new();
    public List<string> CompletedSources { get; set; } = new();
    public List<string> FailedSources { get; set; } = new();
    public Dictionary<string, int> EventsByType { get; set; } = new();
    public string? Limitations { get; set; }
}
