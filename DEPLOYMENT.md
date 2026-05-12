# IIS Memory Monitor - Deployment Guide

## Overview
This Blazor Server application monitors local IIS worker processes (w3wp.exe) on Windows servers, providing real-time visibility into memory usage, CPU time, handle counts, and application pool health with configurable alerting.

## Requirements

### Runtime Requirements
- **Operating System**: Windows Server 2012 R2 or later
- **.NET Runtime**: .NET 8.0 or later
- **IIS**: Internet Information Services with at least one application pool running

### Permissions
The application requires elevated permissions to access IIS metadata and process information:

1. **IIS Metadata Access**: The application pool running this monitor must have permissions to read IIS configuration:
   - Run the app pool under an account with IIS management permissions, OR
   - Grant the app pool identity read access to IIS configuration (`ApplicationHost.config`)

2. **Process Information**: The application needs permissions to read process details:
   - Working Set memory
   - Private memory
   - Handle counts
   - CPU time
   - Process start time

   **Recommended**: Run the application pool as a user with local administrator rights, or grant specific permissions using Process Explorer/ProcDump tools.

3. **Monitoring Itself**: If this Blazor app runs under IIS, it will monitor its own w3wp.exe process as well.

## Configuration

### appsettings.json
Configure monitoring behavior in `appsettings.json`:

```json
{
  "Monitoring": {
    "RefreshIntervalSeconds": 300,
    "DefaultThresholds": {
      "WorkingSetMb": 1024,
      "PrivateMemoryMb": 1024,
      "CpuTimeMinutes": 60,
      "HandleCount": 10000
    },
    "AppPoolThresholds": {
      "YourAppPoolName": {
        "WorkingSetMb": 512,
        "PrivateMemoryMb": 512,
        "CpuTimeMinutes": 30,
        "HandleCount": 5000
      }
    }
  }
}
```

#### Settings
- **RefreshIntervalSeconds**: Auto-refresh interval for the monitoring page (default: 300 = 5 minutes)
- **DefaultThresholds**: Default alert thresholds for all app pools
- **AppPoolThresholds**: Per-app-pool threshold overrides (key = app pool name)

#### Threshold Fields
- **WorkingSetMb**: Working set memory in megabytes
- **PrivateMemoryMb**: Private memory in megabytes
- **CpuTimeMinutes**: Cumulative CPU time in minutes since process start
- **HandleCount**: Number of open handles

### Alert Severity
- **Critical**: Memory usage exceeds threshold by 50% or more
- **Warning**: Memory usage exceeds threshold but less than 50% over
- **Info**: CPU time threshold exceeded (informational only)

## Features

### Real-time Monitoring
- **Process ID (PID)**: Windows process identifier
- **App Pool Name**: Mapped IIS application pool
- **Site Name**: Associated IIS website
- **Working Set**: Physical RAM usage
- **Private Memory**: Private committed memory
- **CPU Time**: Cumulative processor time since start
- **Handle Count**: Number of open handles
- **Threads**: Thread count
- **Uptime**: Time since process started

### Alerting
- **UI Alerts**: Highlighted rows and summary panel for processes exceeding thresholds
- **Logging**: Structured logs written to ASP.NET Core logging infrastructure
- **Suppression**: Duplicate alerts for the same process/metric suppressed for 15 minutes

### Auto-refresh
The page automatically refreshes at the configured interval. Manual refresh is also available.

## Graceful Degradation

The application handles common failure scenarios gracefully:

1. **No IIS Installed**: Service logs warning and returns empty process list
2. **Insufficient Permissions**: IIS metadata mapping fails silently; processes show without app pool/site names
3. **Process Exits During Sampling**: Individual process read failures are logged and skipped
4. **Non-Windows Environment**: Application will compile but fail to find w3wp.exe processes

## Deployment Steps

1. **Publish the Application**:
   ```powershell
   dotnet publish -c Release -o ./publish
   ```

2. **Create IIS Application**:
   - Create a new application pool (or use existing)
   - Ensure the app pool identity has appropriate permissions (see Permissions above)
   - Create a new IIS application pointing to the publish folder
   - Set the .NET CLR version to "No Managed Code"

3. **Configure Thresholds**:
   - Edit `appsettings.json` in the deployment folder
   - Add per-app-pool thresholds as needed

4. **Verify Logging**:
   - Check Windows Event Viewer or configure file logging
   - Alerts are logged with severity matching alert level (Error, Warning, Information)

5. **Test Access**:
   - Browse to the application URL
   - Verify processes are displayed with app pool and site names
   - If app pool/site columns are empty, check IIS permissions

## Troubleshooting

### "Failed to access IIS metadata" in logs
- The application pool identity lacks permissions to read IIS configuration
- Grant the identity membership in IIS_IUSRS or run as administrator

### No processes shown
- No IIS worker processes are currently running
- Check that at least one IIS site/application is active
- Verify the monitoring app can read process information (may require elevated permissions)

### App pool and site names are empty
- IIS metadata access failed (see "Failed to access IIS metadata")
- Process metrics will still display correctly

### High memory usage by the monitor itself
- Reduce RefreshIntervalSeconds to lower refresh frequency
- Check for Blazor circuit leaks (should auto-dispose on user disconnect)

## Security Considerations

- **Local Only**: This monitor only accesses local processes via Windows APIs
- **No Remote Access**: Does not provide remote process monitoring
- **Sensitive Data**: Process metrics may reveal application behavior; secure the monitoring page appropriately
- **Elevated Permissions**: Required permissions are powerful; consider dedicated monitoring identity with minimal required access

## Support

For issues or questions, refer to the project repository or contact your system administrator.
