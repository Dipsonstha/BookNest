using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Marketplace.Api;
using Marketplace.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// The background worker's lifetime behaviour.
/// </summary>
/// <remarks>
/// <para>These drive the real <see cref="OrderExpiryWorker"/> against a stub sweep. The sweep
/// itself is covered against the real database in <see cref="OrderExpiryTests"/>; what matters
/// here is the loop around it - that it waits, never overlaps, survives a failure and stops
/// when the host does. None of that needs a database or a running site.</para>
/// <para>The interval is configured in whole seconds, so these tests take a few seconds each.
/// That is the cost of testing the real timing code rather than a seam invented for the test.</para>
/// </remarks>
public class OrderExpiryWorkerTests
{
    // ---- test doubles --------------------------------------------------------------

    /// <summary>A sweep that counts its calls, and can stall or fail on demand.</summary>
    private sealed class StubSweep : IOrderExpiryService
    {
        private int running;

        public int Calls;
        public int MaxConcurrent;
        public TimeSpan Duration { get; init; } = TimeSpan.Zero;
        public bool Throws { get; init; }

        public async Task<ExpirySweepResult> SweepAsync(DateTime? asOf = null, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Calls);

            var concurrent = Interlocked.Increment(ref running);
            InterlockedMax(ref MaxConcurrent, concurrent);

            try
            {
                if (Duration > TimeSpan.Zero)
                {
                    await Task.Delay(Duration, ct);
                }

                if (Throws)
                {
                    throw new InvalidOperationException("the database is having a bad day");
                }

                return new ExpirySweepResult(0, 0);
            }
            finally
            {
                Interlocked.Decrement(ref running);
            }
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int seen;
            while (value > (seen = Volatile.Read(ref target)))
            {
                if (Interlocked.CompareExchange(ref target, value, seen) == seen)
                {
                    return;
                }
            }
        }
    }

    private sealed record LogLine(LogLevel Level, string Message, Exception? Exception);

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public readonly ConcurrentQueue<LogLine> Lines = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Lines.Enqueue(new LogLine(logLevel, formatter(state, exception), exception));
    }

    private sealed class StaticOptions : IOptionsMonitor<MarketplaceApiOptions>
    {
        private readonly MarketplaceApiOptions value;

        public StaticOptions(CheckoutOptions checkout) =>
            value = new MarketplaceApiOptions { Checkout = checkout };

        public MarketplaceApiOptions CurrentValue => value;

        public MarketplaceApiOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<MarketplaceApiOptions, string?> listener) => null;
    }

    // ---- harness -------------------------------------------------------------------

    private static (OrderExpiryWorker Worker, RecordingLogger<OrderExpiryWorker> Log, ServiceProvider Provider)
        Build(StubSweep sweep, CheckoutOptions checkout)
    {
        var services = new ServiceCollection();
        services.AddScoped<IOrderExpiryService>(_ => sweep);
        var provider = services.BuildServiceProvider();

        var log = new RecordingLogger<OrderExpiryWorker>();

        var worker = new OrderExpiryWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new StaticOptions(checkout),
            log);

        return (worker, log, provider);
    }

    private static CheckoutOptions Every(int seconds, bool enabled = true) => new()
    {
        ExpirySweepEnabled = enabled,
        ExpirySweepIntervalSeconds = seconds,
        ExpirySweepBatchSize = 200,
    };

    // ---- tests ---------------------------------------------------------------------

    [Fact]
    public async Task A_disabled_worker_never_sweeps()
    {
        var sweep = new StubSweep();
        var (worker, log, provider) = Build(sweep, Every(1, enabled: false));
        await using var _ = provider;

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, sweep.Calls);
        Assert.Contains(log.Lines, l => l.Message.Contains("disabled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_worker_waits_one_interval_before_its_first_sweep()
    {
        var sweep = new StubSweep();
        var (worker, _, provider) = Build(sweep, Every(3));
        await using var _p = provider;

        await worker.StartAsync(CancellationToken.None);

        // Well inside the first interval: start-up must not trigger a sweep of its own.
        await Task.Delay(TimeSpan.FromSeconds(1));
        var duringFirstInterval = sweep.Calls;

        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, duringFirstInterval);
    }

    [Fact]
    public async Task Cancelling_the_token_stops_the_worker_cleanly()
    {
        var sweep = new StubSweep();
        var (worker, log, provider) = Build(sweep, Every(1));
        await using var _ = provider;

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromSeconds(1.5));

        Assert.True(sweep.Calls >= 1, "the worker should have swept at least once before stopping");

        await worker.StopAsync(CancellationToken.None);

        // Stopped by running to completion, not by faulting.
        Assert.NotNull(worker.ExecuteTask);
        Assert.True(worker.ExecuteTask!.IsCompletedSuccessfully, "the worker loop should end cleanly");
        Assert.Contains(log.Lines, l => l.Message.Contains("stopped", StringComparison.OrdinalIgnoreCase));

        // And it really has stopped: no further sweeps after shutdown.
        var afterStop = sweep.Calls;
        await Task.Delay(TimeSpan.FromSeconds(1.5));
        Assert.Equal(afterStop, sweep.Calls);
    }

    [Fact]
    public async Task A_sweep_that_throws_is_logged_and_the_worker_keeps_going()
    {
        var sweep = new StubSweep { Throws = true };
        var (worker, log, provider) = Build(sweep, Every(1));
        await using var _ = provider;

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromSeconds(3.5));

        // Still alive after a failure, and still trying.
        Assert.True(sweep.Calls >= 2, $"expected repeated attempts after a failure, saw {sweep.Calls}");
        Assert.NotNull(worker.ExecuteTask);
        Assert.False(worker.ExecuteTask!.IsCompleted, "a failed sweep must not end the worker");

        Assert.Contains(log.Lines, l => l.Level == LogLevel.Error && l.Exception is InvalidOperationException);

        await worker.StopAsync(CancellationToken.None);

        // The host is unaffected: the loop still completes normally on shutdown.
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task Sweeps_never_overlap_even_when_one_runs_longer_than_the_interval()
    {
        // Each sweep takes longer than the gap between sweeps. A timer would pile them up; the
        // loop awaits each one, so they stay strictly sequential.
        var sweep = new StubSweep { Duration = TimeSpan.FromSeconds(2) };
        var (worker, _, provider) = Build(sweep, Every(1));
        await using var _p = provider;

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromSeconds(7));
        await worker.StopAsync(CancellationToken.None);

        Assert.True(sweep.Calls >= 2, $"expected more than one sweep in the window, saw {sweep.Calls}");
        Assert.Equal(1, sweep.MaxConcurrent);
    }
}
