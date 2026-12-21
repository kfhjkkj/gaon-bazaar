namespace GaonBazaar.Api.Services;

public sealed class RiderOfferEscalationService(
    IServiceScopeFactory scopeFactory,
    ILogger<RiderOfferEscalationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var dispatch = scope.ServiceProvider.GetRequiredService<RiderDispatchService>();
                await dispatch.ExpirePendingOffersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to expire and reassign rider offers");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
