using IisMemoryMonitor.Models;

namespace IisMemoryMonitor.Services;

public interface IAlertNotificationService
{
    void NotifyAlerts(List<ProcessInfo> processes);
}

public class LoggingAlertNotificationService : IAlertNotificationService
{
    private readonly ILogger<LoggingAlertNotificationService> _logger;
    private readonly Dictionary<string, DateTime> _lastNotified = new();
    private readonly TimeSpan _suppressionWindow = TimeSpan.FromMinutes(15);

    public LoggingAlertNotificationService(ILogger<LoggingAlertNotificationService> logger)
    {
        _logger = logger;
    }

    public void NotifyAlerts(List<ProcessInfo> processes)
    {
        var now = DateTime.Now;

        foreach (var process in processes.Where(p => p.HasAlerts))
        {
            foreach (var alert in process.Alerts)
            {
                var alertKey = $"{process.ProcessId}_{alert.Metric}";

                // Suppress duplicate alerts within the suppression window
                if (_lastNotified.TryGetValue(alertKey, out var lastTime) && 
                    now - lastTime < _suppressionWindow)
                {
                    continue;
                }

                _lastNotified[alertKey] = now;

                var logLevel = alert.Severity switch
                {
                    "Critical" => LogLevel.Error,
                    "Warning" => LogLevel.Warning,
                    _ => LogLevel.Information
                };

                _logger.Log(logLevel, 
                    "Alert [{Severity}] for {AppPool} (PID {ProcessId}, Site: {Site}): {Message}",
                    alert.Severity,
                    process.AppPoolName ?? "Unknown",
                    process.ProcessId,
                    process.SiteName ?? "Unknown",
                    alert.Message);
            }
        }

        // Clean up old suppression entries
        var keysToRemove = _lastNotified
            .Where(kvp => now - kvp.Value > _suppressionWindow.Add(TimeSpan.FromMinutes(5)))
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in keysToRemove)
        {
            _lastNotified.Remove(key);
        }
    }
}
