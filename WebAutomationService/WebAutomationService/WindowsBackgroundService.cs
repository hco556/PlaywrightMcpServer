using System.Diagnostics;

namespace WebAutomationService
{
    public sealed class WindowsBackgroundService(
    JokeService jokeService,
    ILogger<WindowsBackgroundService> logger) : BackgroundService
    {
        private Process? _process;
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    string joke = jokeService.GetJoke();
                    logger.LogWarning("{Joke}", joke);
                    if (_process == null || _process.HasExited)
                    {
                        logger.LogInformation("Starting PlaywrightMcpServer.exe at: {time}", DateTimeOffset.Now);
                        logger.LogInformation(Environment.UserName);
                        var psi = new ProcessStartInfo
                        {
                            FileName = @"C:\Users\hcopp\Documents\Work\playwright-dockerless-mcp\PlaywrightMcpServer\bin\Release\net8.0\win-x64\publish\PlaywrightMcpServer.exe",
                            Arguments = "--http --port 8083",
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
                    }
                    else
                    {
                        logger.LogInformation("PlaywrightMcpServer.exe is already running.");
                    }
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // When the stopping token is canceled, for example, a call made from services.msc,
                // we shouldn't exit with a non-zero exit code. In other words, this is expected...
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Message}", ex.Message);

                // Terminates this process and returns an exit code to the operating system.
                // This is required to avoid the 'BackgroundServiceExceptionBehavior', which
                // performs one of two scenarios:
                // 1. When set to "Ignore": will do nothing at all, errors cause zombie services.
                // 2. When set to "StopHost": will cleanly stop the host, and log errors.
                //
                // In order for the Windows Service Management system to leverage configured
                // recovery options, we need to terminate the process with a non-zero exit code.
                Environment.Exit(1);
            }
        }
    }
    //public class Worker : BackgroundService
    //{
    //    private readonly ILogger<Worker> _logger;

    //    public Worker(ILogger<Worker> logger)
    //    {
    //        _logger = logger;
    //    }

    //    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    //    {
    //        while (!stoppingToken.IsCancellationRequested)
    //        {
    //            if (_logger.IsEnabled(LogLevel.Information))
    //            {
    //                _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
    //            }
    //            await Task.Delay(1000, stoppingToken);
    //        }
    //    }
    //}
}
