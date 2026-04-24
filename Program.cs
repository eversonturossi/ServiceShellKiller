
using System;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

string text = Path.Combine(AppContext.BaseDirectory, "logs");
try
{
    if (!Directory.Exists(text))
    {
        Directory.CreateDirectory(text);
    }
}
catch (Exception ex)
{
    text = Path.Combine(Path.GetTempPath(), "ServiceShellKiller", "logs");
    Directory.CreateDirectory(text);
    Console.WriteLine("Aviso: Usando pasta temporária para logs: " + text);
    Console.WriteLine("Erro ao criar pasta original: " + ex.Message);
}
Log.Logger = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Console().WriteTo.File(Path.Combine(text, "log-.txt"), LogEventLevel.Verbose, "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}", null, retainedFileCountLimit: 30, fileSizeLimitBytes: 1073741824L, levelSwitch: null, buffered: false, shared: false, flushToDiskInterval: null, rollingInterval: RollingInterval.Day).CreateLogger();
try
{
    Log.Information("Iniciando ServiceShellKiller");
    Log.Information("Diretório base: {BaseDirectory}", AppContext.BaseDirectory);
    Log.Information("Diretório de logs: {LogsPath}", text);
    IHost host = Host.CreateDefaultBuilder(args).UseWindowsService().UseSerilog()
        .ConfigureServices(delegate (IServiceCollection services)
        {
            services.AddHostedService<Worker>();
        })
        .Build();
    Log.Information("Host construído com sucesso, iniciando execução...");
    host.Run();
    Log.Information("Host encerrado normalmente");
}
catch (Exception exception)
{
    Log.Fatal(exception, "Aplicação encerrada inesperadamente");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

