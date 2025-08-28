using KertzService2F;
using Serilog;
using Serilog.Events;

// 1️ 建立 Log 資料夾
string basePath = AppContext.BaseDirectory;  // 取得程式執行目錄
string logDirectory = Path.Combine(basePath, "Log");

// 確保資料夾存在
if (!Directory.Exists(logDirectory))
{
    Directory.CreateDirectory(logDirectory);
}

// 2️ 設定 Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(logDirectory, "info.txt"),
        restrictedToMinimumLevel: LogEventLevel.Information,
        rollingInterval: RollingInterval.Day
    )
    .WriteTo.File(
        Path.Combine(logDirectory, "error.txt"),
        restrictedToMinimumLevel: LogEventLevel.Error,
        rollingInterval: RollingInterval.Day
    )
    .CreateLogger();

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog() // ← 改Log用的東西
    .ConfigureServices(services =>
    {
        services.AddWindowsService();
        services.AddHostedService<Worker>();
        services.AddSingleton<PlcService>(); // 註冊 PlcService
    })
    .Build();

host.Run();
