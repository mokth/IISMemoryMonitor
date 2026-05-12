using IisMemoryMonitor.Services;
using IisMemoryMonitor.Models;

var builder = WebApplication.CreateBuilder(args);

// Configure options
builder.Services.Configure<MonitoringOptions>(
    builder.Configuration.GetSection(MonitoringOptions.SectionName));

// Register services
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddSingleton<IisMonitorService>();
builder.Services.AddSingleton<IAlertNotificationService, LoggingAlertNotificationService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();