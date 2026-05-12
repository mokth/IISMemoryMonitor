using System.Diagnostics;
using Microsoft.Web.Administration;
using Microsoft.Extensions.Options;
using IisMemoryMonitor.Models;

namespace IisMemoryMonitor.Services;

public class IisMonitorService
{
    private readonly ILogger<IisMonitorService> _logger;
    private readonly MonitoringOptions _options;

    public IisMonitorService(ILogger<IisMonitorService> logger, IOptions<MonitoringOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public List<ProcessInfo> GetProcesses()
    {
        var processes = Process.GetProcessesByName("w3wp");
        var appPoolMap = GetAppPoolMapping();

        return processes.Select(p =>
        {
            try
            {
                if (p.HasExited)
                    return null;

                var processInfo = new ProcessInfo
                {
                    ProcessId = p.Id,
                    ProcessName = p.ProcessName,
                    WorkingSetMb = Math.Round(p.WorkingSet64 / 1024d / 1024d, 2),
                    PrivateMemoryMb = Math.Round(p.PrivateMemorySize64 / 1024d / 1024d, 2),
                    HandleCount = p.HandleCount,
                    Threads = p.Threads.Count,
                    StartTime = p.StartTime,
                    Uptime = DateTime.Now - p.StartTime,
                    CpuTime = p.TotalProcessorTime
                };

                // Map to IIS app pool and site
                if (appPoolMap.TryGetValue(p.Id, out var appPoolInfo))
                {
                    processInfo.AppPoolName = appPoolInfo.AppPoolName;
                    processInfo.SiteName = appPoolInfo.SiteName;
                }

                // Evaluate thresholds
                EvaluateThresholds(processInfo);

                return processInfo;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read process {ProcessId}", p.Id);
                return null;
            }
        })
        .Where(x => x != null)
        .Cast<ProcessInfo>()
        .OrderByDescending(x => x.WorkingSetMb)
        .ToList();
    }

    private void EvaluateThresholds(ProcessInfo processInfo)
    {
        var thresholds = GetThresholdsForAppPool(processInfo.AppPoolName);

        if (processInfo.WorkingSetMb > thresholds.WorkingSetMb)
        {
            processInfo.Alerts.Add(new AlertInfo
            {
                Metric = "Working Set (MB)",
                CurrentValue = processInfo.WorkingSetMb,
                ThresholdValue = thresholds.WorkingSetMb,
                Severity = processInfo.WorkingSetMb > thresholds.WorkingSetMb * 1.5 ? "Critical" : "Warning"
            });
        }

        if (processInfo.PrivateMemoryMb > thresholds.PrivateMemoryMb)
        {
            processInfo.Alerts.Add(new AlertInfo
            {
                Metric = "Private Memory (MB)",
                CurrentValue = processInfo.PrivateMemoryMb,
                ThresholdValue = thresholds.PrivateMemoryMb,
                Severity = processInfo.PrivateMemoryMb > thresholds.PrivateMemoryMb * 1.5 ? "Critical" : "Warning"
            });
        }

        if (processInfo.HandleCount > thresholds.HandleCount)
        {
            processInfo.Alerts.Add(new AlertInfo
            {
                Metric = "Handle Count",
                CurrentValue = processInfo.HandleCount,
                ThresholdValue = thresholds.HandleCount,
                Severity = "Warning"
            });
        }

        var cpuMinutes = processInfo.CpuTime.TotalMinutes;
        if (cpuMinutes > thresholds.CpuTimeMinutes)
        {
            processInfo.Alerts.Add(new AlertInfo
            {
                Metric = "CPU Time (minutes)",
                CurrentValue = cpuMinutes,
                ThresholdValue = thresholds.CpuTimeMinutes,
                Severity = "Info"
            });
        }
    }

    private ThresholdOptions GetThresholdsForAppPool(string appPoolName)
    {
        if (!string.IsNullOrEmpty(appPoolName) && 
            _options.AppPoolThresholds.TryGetValue(appPoolName, out var appPoolThresholds))
        {
            return appPoolThresholds;
        }

        return _options.DefaultThresholds;
    }

    private Dictionary<int, (string AppPoolName, string SiteName)> GetAppPoolMapping()
    {
        var mapping = new Dictionary<int, (string, string)>();

        try
        {
            using var serverManager = new ServerManager();

            foreach (var appPool in serverManager.ApplicationPools)
            {
                try
                {
                    var workerProcesses = appPool.WorkerProcesses;
                    foreach (var wp in workerProcesses)
                    {
                        var siteName = GetSiteNameForAppPool(serverManager, appPool.Name);
                        mapping[wp.ProcessId] = (appPool.Name, siteName);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Could not read worker processes for app pool {AppPool}", appPool.Name);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to access IIS metadata. Ensure the app runs with sufficient permissions.");
        }

        return mapping;
    }

    private string GetSiteNameForAppPool(ServerManager serverManager, string appPoolName)
    {
        try
        {
            var site = serverManager.Sites
                .FirstOrDefault(s => s.Applications.Any(a => a.ApplicationPoolName == appPoolName));
            return site?.Name ?? "";
        }
        catch
        {
            return "";
        }
    }

    public (bool Success, string Message) RecycleAppPoolForProcess(int processId)
    {
        try
        {
            using var serverManager = new ServerManager();

            foreach (var appPool in serverManager.ApplicationPools)
            {
                foreach (var workerProcess in appPool.WorkerProcesses)
                {
                    if (workerProcess.ProcessId == processId)
                    {
                        appPool.Recycle();

                        _logger.LogWarning(
                            "Recycled app pool {AppPoolName} for worker process {ProcessId}",
                            appPool.Name,
                            processId);

                        return (true, $"Recycled app pool '{appPool.Name}' for PID {processId}");
                    }
                }
            }

            _logger.LogWarning("No IIS app pool found for PID {ProcessId}", processId);
            return (false, $"No IIS app pool found for PID {processId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to recycle app pool for PID {ProcessId}", processId);
            return (false, $"Recycle failed: {ex.Message}");
        }
    }
}