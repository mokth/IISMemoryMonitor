namespace IisMemoryMonitor.Models;

public class MonitoringOptions
{
    public const string SectionName = "Monitoring";

    public int RefreshIntervalSeconds { get; set; } = 300; // 5 minutes default

    public ThresholdOptions DefaultThresholds { get; set; } = new();

    public Dictionary<string, ThresholdOptions> AppPoolThresholds { get; set; } = new();
}

public class ThresholdOptions
{
    public double WorkingSetMb { get; set; } = 1024; // 1 GB default
    public double PrivateMemoryMb { get; set; } = 1024; // 1 GB default
    public double CpuTimeMinutes { get; set; } = 60; // 1 hour default
    public int HandleCount { get; set; } = 10000;
}
