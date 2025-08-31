using Aggregator.Api.Models;
using Aggregator.Api.Services.Clients;
using Aggregator.Api.Services.Stats;
using Microsoft.Extensions.Caching.Memory;

namespace Aggregator.Api.Services;

public interface IAggregationService
{
    Task<IEnumerable<AggregatedItem>> AggregateAsync(string query, string? sortBy = null, CancellationToken ct = default);
}

public class AggregationService : IAggregationService
{
    private readonly IEnumerable<IApiClient> _clients;
    private readonly IMemoryCache _cache;
    private readonly RequestStatistics _stats;
    private readonly ILogger<AggregationService> _logger;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromSeconds(30);

    public AggregationService(IEnumerable<IApiClient> clients, IMemoryCache cache, RequestStatistics stats, ILogger<AggregationService> log)
    {
        _clients = clients;
        _cache = cache;
        _stats = stats;
        _logger = log;
    }

    public async Task<IEnumerable<AggregatedItem>> AggregateAsync(string query, string? sortBy = null, CancellationToken ct = default)
    {
        _stats.IncrementTotalRequests();

        var cacheKey = $"agg:{query}:{sortBy}";
        if (_cache.TryGetValue(cacheKey, out IEnumerable<AggregatedItem> cached))
        {
            _stats.IncrementCacheHits();
            _logger.LogInformation("Cache hit for query {Query}", query);
            return cached;
        }

        _logger.LogInformation("Fetching new results for query {Query}", query);

        var tasks = _clients.Select(c => SafeCallClient(c, query, ct)).ToArray();
        var results = await Task.WhenAll(tasks);
        var merged = results.SelectMany(r => r).ToList();

        // basic sorting
        merged = sortBy?.ToLower() switch
        {
            "date" => merged.OrderByDescending(m => m.PublishedAt).ToList(),
            _ => merged.OrderByDescending(m => m.Score ?? 0).ToList()
        };

        _cache.Set(cacheKey, merged, _cacheDuration);
        return merged;
    }

    private async Task<IEnumerable<AggregatedItem>> SafeCallClient(IApiClient client, string query, CancellationToken ct)
    {
        try
        {
            return await client.SearchAsync(query, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Client {Client} failed", client.Name);
            _stats.IncrementFailures(client.Name);
            throw new Exception(ex.Message);
        }
    }
}
