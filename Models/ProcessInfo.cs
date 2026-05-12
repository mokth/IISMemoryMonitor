namespace IisMemoryMonitor.Models;

public class ProcessInfo
{
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = "";
    public string AppPoolName { get; set; } = "";
    public string SiteName { get; set; } = "";

    public double WorkingSetMb { get; set; }
    public double PrivateMemoryMb { get; set; }
    public int HandleCount { get; set; }
    public int Threads { get; set; }

    public DateTime StartTime { get; set; }
    public TimeSpan Uptime { get; set; }
    public TimeSpan CpuTime { get; set; }

    public List<AlertInfo> Alerts { get; set; } = new();
    public bool HasAlerts => Alerts.Count > 0;
}

public class AlertInfo
{
    public string Metric { get; set; } = "";
    public double CurrentValue { get; set; }
    public double ThresholdValue { get; set; }
    public string Severity { get; set; } = "Warning"; // Warning, Critical
    public DateTime DetectedAt { get; set; } = DateTime.Now;

    public string Message => $"{Metric} exceeded: {CurrentValue:F2} > {ThresholdValue:F2}";
}
