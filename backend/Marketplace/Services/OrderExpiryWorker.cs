using Marketplace.Api;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Marketplace.Services;

/// <summary>
/// Runs <see cref="IOrderExpiryService.SweepAsync"/> on a timer inside the application host.
/// </summary>
/// <remarks>
/// <para>This is the production caller the sweep never had. Without it an abandoned checkout
/// holds its reserved stock forever, because stock is decremented when the order is created and
/// only the sweep gives it back.</para>
///
/// <para><b>No job framework.</b> The host is already running; a loop inside it is the smallest
/// thing that works. There is no Hangfire, Quartz, cron, queue or second process.</para>
///
/// <para><b>Safe on more than one instance.</b> Nothing here coordinates with other instances
/// and nothing needs to. The concurrency boundary is the conditional
/// <c>UPDATE ... WHERE Status = Pending</c> inside the sweep: exactly one caller can claim an
/// order, and only the caller that claimed it restores the stock. Two instances sweeping at the
/// same moment duplicate some reads and no writes.</para>
/// </remarks>
internal sealed class OrderExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly IOptionsMonitor<MarketplaceApiOptions> options;
    private readonly ILogger<OrderExpiryWorker> logger;

    public OrderExpiryWorker(
        IServiceScopeFactory scopes,
        IOptionsMonitor<MarketplaceApiOptions> options,
        ILogger<OrderExpiryWorker> logger)
    {
        this.scopes = scopes;
        this.options = options;
        this.logger = logger;
    }

    private CheckoutOptions Checkout => options.CurrentValue.Checkout;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Checkout.ExpirySweepEnabled)
        {
            logger.LogInformation(
                "Order expiry sweep is disabled (Marketplace:Checkout:ExpirySweepEnabled). " +
                "This instance will not expire any orders.");
            return;
        }

        logger.LogInformation(
            "Order expiry sweep started: every {Interval}s, up to {Batch} orders, " +
            "online window {OnlineMinutes}m, cash-on-delivery window {CashDays}d",
            Checkout.ExpirySweepIntervalSeconds,
            Checkout.ExpirySweepBatchSize,
            Checkout.OnlineUnpaidExpiryMinutes,
            Checkout.CashPendingExpiryDays);

        while (!stoppingToken.IsCancellationRequested)
        {
            // Wait before the first sweep as well as between sweeps. Nothing is urgent at
            // start-up, and this keeps the sweep off the critical path while the host warms up.
            if (!await DelayAsync(stoppingToken))
            {
                break;
            }

            await RunOneSweepAsync(stoppingToken);
        }

        logger.LogInformation("Order expiry sweep stopped.");
    }

    /// <summary>Waits one interval. Returns false when the host is shutting down.</summary>
    private async Task<bool> DelayAsync(CancellationToken stoppingToken)
    {
        var seconds = Checkout.ExpirySweepIntervalSeconds > 0
            ? Checkout.ExpirySweepIntervalSeconds
            : 60;

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds), stoppingToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Runs one sweep in its own dependency-injection scope.
    /// </summary>
    /// <remarks>
    /// <para>The worker is a singleton and <see cref="IOrderExpiryService"/> is scoped, so the
    /// scope is created per sweep and disposed with it. Holding one <c>DbContext</c> for the
    /// lifetime of the process would accumulate tracked entities and keep a connection open
    /// between sweeps.</para>
    /// <para>Sweeps cannot overlap: the loop awaits this before waiting for the next interval.</para>
    /// </remarks>
    private async Task RunOneSweepAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();

            var expiry = scope.ServiceProvider.GetRequiredService<IOrderExpiryService>();
            var result = await expiry.SweepAsync(null, stoppingToken);

            if (result.OrdersExpired > 0)
            {
                logger.LogInformation(
                    "Expiry sweep cancelled {Orders} order(s) and released {Lines} line(s) of stock",
                    result.OrdersExpired, result.ListingsRestocked);
            }
            else
            {
                logger.LogDebug("Expiry sweep found nothing to do.");
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down mid-sweep. The transaction rolls back; the order stays Pending and
            // is picked up by whichever instance sweeps next.
        }
        catch (Exception ex)
        {
            // A failed sweep must never bring the host down with it. A transient database fault
            // is the expected case here, and the next interval simply tries again.
            logger.LogError(ex, "The order expiry sweep failed. The next sweep will retry.");
        }
    }
}
