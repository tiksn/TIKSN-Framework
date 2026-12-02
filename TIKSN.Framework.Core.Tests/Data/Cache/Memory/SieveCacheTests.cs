using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using TIKSN.Data.Cache.Memory;
using TIKSN.DependencyInjection;
using Xunit;
using static LanguageExt.Prelude;

namespace TIKSN.Tests.Data.Cache.Memory;

public sealed class SieveCacheTests
{
    [Fact]
    public async Task GivenCachedValue_WhenRequestedAgain_ThenSourceIsNotCalled()
    {
        await using var cache = CreateCache<string, int>();
        var sourceCalls = 0;

        var first = await cache.FindOrCreateAsync("key", _ =>
        {
            sourceCalls++;
            return ValueTask.FromResult(Some(42));
        }, TestContext.Current.CancellationToken);
        var second = await cache.FindOrCreateAsync("key", _ =>
        {
            sourceCalls++;
            return ValueTask.FromResult(Some(24));
        }, TestContext.Current.CancellationToken);

        first.ShouldBe(Some(42));
        second.ShouldBe(Some(42));
        sourceCalls.ShouldBe(1);
    }

    [Fact]
    public async Task GivenMissingValue_WhenRequestedAgain_ThenSourceIsCalledAgain()
    {
        await using var cache = CreateCache<string, int>();
        var sourceCalls = 0;

        var first = await cache.FindOrCreateAsync("key", _ =>
        {
            sourceCalls++;
            return ValueTask.FromResult(Option<int>.None);
        }, TestContext.Current.CancellationToken);
        var second = await cache.FindOrCreateAsync("key", _ =>
        {
            sourceCalls++;
            return ValueTask.FromResult(Some(42));
        }, TestContext.Current.CancellationToken);

        first.IsNone.ShouldBeTrue();
        second.ShouldBe(Some(42));
        sourceCalls.ShouldBe(2);
    }

    [Fact]
    public async Task GivenConcurrentRequests_WhenSourceIsSlow_ThenSourceIsCalledOnce()
    {
        await using var cache = CreateCache<string, int>();
        var sourceStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sourceCalls = 0;

        ValueTask<Option<int>> GetValue(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref sourceCalls);
            sourceStarted.TrySetResult();
            return new ValueTask<Option<int>>(LoadAsync(cancellationToken));
        }

        async Task<Option<int>> LoadAsync(CancellationToken cancellationToken)
        {
            await releaseSource.Task.WaitAsync(cancellationToken);
            return Some(42);
        }

        var tasks = Enumerable.Range(0, 8)
            .Select(_ => cache.FindOrCreateAsync("key", GetValue, TestContext.Current.CancellationToken).AsTask())
            .ToArray();

        await sourceStarted.Task;
        releaseSource.TrySetResult();
        var results = await Task.WhenAll(tasks);

        results.ShouldAllBe(result => result == Some(42));
        sourceCalls.ShouldBe(1);
    }

    [Fact]
    public async Task GivenFullCache_WhenAnotherValueIsAdded_ThenOldValueIsEvicted()
    {
        var evicted = new ConcurrentQueue<string>();
        await using var cache = CreateCache<string, int>(1, (key, _) => evicted.Enqueue(key));

        for (var i = 0; i < 8; i++)
        {
            var key = i == 0 ? "first" : $"key-{i}";
            _ = await cache.FindOrCreateAsync(key, _ => ValueTask.FromResult(Some(i)),
                TestContext.Current.CancellationToken);
        }

        cache.TryGetValue("first", out _).ShouldBeFalse();
        cache.TryGetValue("key-7", out var value).ShouldBeTrue();
        value.ShouldBe(7);
        evicted.ShouldContain("first");
    }

    [Fact]
    public async Task GivenCancellationDuringSourceLoad_WhenRequested_ThenValueIsNotCached()
    {
        await using var cache = CreateCache<string, int>();
        var sourceStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var linkedCancellationSource =
            CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var request = cache.FindOrCreateAsync("key", async cancellationToken =>
        {
            sourceStarted.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return Some(42);
        }, linkedCancellationSource.Token).AsTask();

        await sourceStarted.Task;
        linkedCancellationSource.Cancel();

        await Should.ThrowAsync<OperationCanceledException>(() => request);
        cache.TryGetValue("key", out _).ShouldBeFalse();
    }

    [Fact]
    public void GivenFrameworkServices_WhenSieveCacheIsNotAdded_ThenSieveCacheIsNotRegistered()
    {
        var services = new ServiceCollection();
        _ = services.AddFrameworkCore();
        using var provider = services.BuildServiceProvider();

        provider.GetService<ISieveCache<string, int>>().ShouldBeNull();
    }

    [Fact]
    public async Task GivenSieveCacheRegistration_WhenResolved_ThenConfiguredCapacityIsUsed()
    {
        var services = new ServiceCollection();
        _ = services.AddSieveCache<string, int>(options => options.Capacity = 1);
        await using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<ISieveCache<string, int>>();

        for (var i = 0; i < 8; i++)
        {
            var key = i == 0 ? "first" : $"key-{i}";
            _ = await cache.FindOrCreateAsync(key, _ => ValueTask.FromResult(Some(i)),
                TestContext.Current.CancellationToken);
        }

        cache.TryGetValue("first", out _).ShouldBeFalse();
        cache.TryGetValue("key-7", out var value).ShouldBeTrue();
        value.ShouldBe(7);
    }

    [Fact]
    public void GivenSieveCacheRegistrationWithoutCapacity_WhenResolved_ThenCapacityValidationFails()
    {
        var services = new ServiceCollection();
        _ = services.AddSieveCache<string, int>();
        using var provider = services.BuildServiceProvider();

        Should.Throw<OptionsValidationException>(
            () => provider.GetRequiredService<ISieveCache<string, int>>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenSieveCacheRegistrationWithNonPositiveCapacity_WhenResolved_ThenCapacityValidationFails(
        int capacity)
    {
        var services = new ServiceCollection();
        _ = services.AddSieveCache<string, int>(options => options.Capacity = capacity);
        using var provider = services.BuildServiceProvider();

        Should.Throw<OptionsValidationException>(
            () => provider.GetRequiredService<ISieveCache<string, int>>());
    }

    private static SieveCache<TKey, TValue> CreateCache<TKey, TValue>(
        int capacity = 4,
        Action<TKey, TValue>? eviction = null)
        where TKey : notnull
        where TValue : notnull
    {
        var options = Options.Create(new SieveCacheOptions<TKey, TValue>
        {
            Capacity = capacity,
            Eviction = eviction,
        });
        return new SieveCache<TKey, TValue>(options);
    }
}
