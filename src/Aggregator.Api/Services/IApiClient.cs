using Aggregator.Api.Models;

namespace Aggregator.Api.Services;

public interface IApiClient
{
    string Name { get; }
    Task<IEnumerable<AggregatedItem>> SearchAsync(string query, CancellationToken ct = default);
}
