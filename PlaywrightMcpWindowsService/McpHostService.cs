using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace PlaywrightMcpWindowsService
{
  
    public class McpHostService(ILogger<McpHostService> logger) : BackgroundService
    {
        private Process? _process;

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
            }

            var psi = new ProcessStartInfo
            {
                FileName = "C:\\Automation\\PlaywrightMcpServer.exe",
                Arguments = "--http --port 5000",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            _process = Process.Start(psi);

            _process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null) Console.WriteLine(e.Data);
            };
            _process.BeginOutputReadLine();

            _process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null) Console.WriteLine("ERR: " + e.Data);
            };
            _process.BeginErrorReadLine();

            stoppingToken.Register(() =>
            {
                try { _process?.Kill(true); } catch { }
            });

            //while (!stoppingToken.IsCancellationRequested)
            //{
            //    await Task.Delay(1000, stoppingToken);
            //}
            return Task.CompletedTask;
     
        }
    }
}
