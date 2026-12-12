namespace LHA.Tax.Consumer;

public class Worker(ILogger<Worker> logger, TimeProvider timeProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Worker running at: {time}", timeProvider.GetLocalNow());
            }
            await Task.Delay(1000, stoppingToken);
        }
    }
}
