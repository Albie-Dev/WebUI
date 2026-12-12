using LHA.UnitOfWork;
using LHA.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LHA.EventBus.Kafka;

/// <summary>
/// Background service that periodically processes pending outbox messages
/// and forwards them to Kafka.
/// </summary>
internal sealed class KafkaOutboxProcessorBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<EventBusOptions> options,
    ILogger<KafkaOutboxProcessorBackgroundService> logger) : BackgroundService
{
    private readonly EventBusOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.EnableOutbox)
        {
            logger.LogInformation("Kafka outbox processor is disabled (EnableOutbox=false). Stopping.");
            return;
        }

        logger.LogInformation("Kafka outbox processor starting. Polling interval: {Interval}s",
            _options.OutboxPollingInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessTenantBatchAsync(null, null, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing host Kafka outbox batch.");
            }

            try
            {
                using var tenantStoreScope = scopeFactory.CreateScope();
                var tenants = await tenantStoreScope.ServiceProvider
                    .GetRequiredService<ITenantStore>()
                    .GetListAsync(stoppingToken);

                foreach (var tenant in tenants.Where(tenant => tenant.Status == LHA.Core.CMasterStatus.Active))
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    try
                    {
                        await ProcessTenantBatchAsync(tenant.Id, tenant.Name, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error processing Kafka outbox batch for tenant {TenantId}.",
                            tenant.Id);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing Kafka outbox batch.");
            }

            await Task.Delay(_options.OutboxPollingInterval, stoppingToken);
        }
    }

    private async Task ProcessTenantBatchAsync(
        Guid? tenantId,
        string? tenantName,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using var tenantScope = currentTenant.Change(tenantId, tenantName);

        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        await using var uow = uowManager.Begin();

        var processor = scope.ServiceProvider.GetRequiredService<KafkaOutboxProcessor>();
        await processor.ProcessBatchAsync(cancellationToken);

        await uow.CompleteAsync(cancellationToken);
    }
}
