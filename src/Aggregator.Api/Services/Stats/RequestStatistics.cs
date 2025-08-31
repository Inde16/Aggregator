using System.Collections.Concurrent;

namespace Aggregator.Api.Services.Stats;

/// <summary>
/// Thread-safe in-memory request statistics.
/// Tracks total requests, cache hits, and per-client failures.
/// </summary>
public class RequestStatistics
{
    private long _totalRequests = 0;
    private long _cacheHits = 0;
    private readonly ConcurrentDictionary<string, long> _failures = new();

    public void IncrementTotalRequests() => System.Threading.Interlocked.Increment(ref _totalRequests);
    public void IncrementCacheHits() => System.Threading.Interlocked.Increment(ref _cacheHits);
    public void IncrementFailures(string client) => _failures.AddOrUpdate(client, 1, (_, old) => old + 1);

    public long TotalRequests => _totalRequests;
    public long CacheHits => _cacheHits;
    public IDictionary<string, long> Failures => _failures;
}
