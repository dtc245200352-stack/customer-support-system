namespace Support.AssignmentWorker;

public sealed class AssignmentWorker(ILogger<AssignmentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Worker scaffold started. RabbitMQ consumer is not implemented yet.");
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Worker stopped cleanly.");
        }
    }
}
