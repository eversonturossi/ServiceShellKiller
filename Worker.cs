using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

public class Worker(ILogger<Worker> logger, IConfiguration configuration) : BackgroundService
{
    private readonly string _targetProcessPath = "C:\\Program Files (x86)\\Dell\\UpdateService\\ServiceShell.exe";

    private readonly int _checkIntervalSeconds = configuration.GetValue("ProcessKiller:CheckIntervalSeconds", 30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ServiceShellKiller iniciado. Monitorando processo: {ProcessPath}", _targetProcessPath);
        logger.LogInformation("Intervalo de verificação: {Interval} segundos", _checkIntervalSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                CheckAndKillProcess();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Erro ao verificar/encerrar processos");
            }
            await Task.Delay(TimeSpan.FromSeconds(_checkIntervalSeconds), stoppingToken);
        }
    }

    private void CheckAndKillProcess()
    {
        Process[] processes = Process.GetProcesses();
        List<Process> list = processes.Where(delegate (Process p)
        {
            try
            {
                ProcessModule? mainModule = p.MainModule;
                return mainModule != null && mainModule.FileName?.Equals(_targetProcessPath, StringComparison.OrdinalIgnoreCase) == true;
            }
            catch
            {
                return false;
            }
        }).ToList();
        if (list.Any())
        {
            foreach (Process item in list)
            {
                try
                {
                    logger.LogWarning("Processo encontrado! PID: {ProcessId}, Nome: {ProcessName}, Caminho: {Path}", item.Id, item.ProcessName, _targetProcessPath);
                    item.Kill();
                    item.WaitForExit(5000);
                    logger.LogInformation("Processo {ProcessName} (PID: {ProcessId}) foi encerrado com sucesso", item.ProcessName, item.Id);
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Erro ao encerrar processo {ProcessName} (PID: {ProcessId})", item.ProcessName, item.Id);
                }
                finally
                {
                    item.Dispose();
                }
            }
            return;
        }
        logger.LogDebug("Nenhuma instância do processo {ProcessPath} encontrada", _targetProcessPath);
    }
}
