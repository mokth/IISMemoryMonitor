# IIS Memory Monitor - Blazor Server

A real-time monitoring application for IIS worker processes with configurable alerting and automatic app pool mapping.

## Features

- **Real-time Process Monitoring**: Track all local w3wp.exe processes
- **Rich Metrics**:
  - Working Set (RAM usage)
  - Private Memory
  - CPU Time (cumulative)
  - Handle Count
  - Thread Count
  - Process Uptime
- **IIS Integration**: Automatic mapping to application pool and site names
- **Configurable Alerts**: Per-app-pool or default thresholds with severity levels
- **Auto-refresh**: Configurable polling interval (default: 5 minutes)
- **Alert Notifications**: Visual UI alerts + structured logging with smart suppression
- **Graceful Degradation**: Works with limited permissions (shows process metrics even without IIS metadata access)
- Built using Blazor Server (.NET 8)

## Requirements

- Windows Server with IIS installed
- .NET 8 SDK or Runtime
- Appropriate permissions to read IIS configuration and process information (see [DEPLOYMENT.md](DEPLOYMENT.md))

## Quick Start

### Run Locally

```bash
dotnet restore
dotnet run
```

Open browser to:
```text
https://localhost:59812
```

### Configuration

Edit `appsettings.json` to customize thresholds and refresh interval:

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
      "MyAppPool": {
        "WorkingSetMb": 512,
        "PrivateMemoryMb": 512,
        "CpuTimeMinutes": 30,
        "HandleCount": 5000
      }
    }
  }
}
```

## Deployment

```bash
dotnet publish -c Release -o ./publish
```

Deploy published files to IIS. See [DEPLOYMENT.md](DEPLOYMENT.md) for detailed instructions, permission requirements, and troubleshooting.

## Technology

- .NET 8 Blazor Server
- Microsoft.Web.Administration (IIS integration)
- System.Diagnostics.Process API

## Notes

- **Permissions**: Application requires elevated permissions to read IIS metadata and process information
- **Local Only**: Monitors only local IIS worker processes on the same server
- **Best Practice**: Deploy directly on the IIS server you want to monitor
- Alert suppression prevents duplicate notifications for 15 minutes per process/metric

For detailed deployment guidance, see [DEPLOYMENT.md](DEPLOYMENT.md).