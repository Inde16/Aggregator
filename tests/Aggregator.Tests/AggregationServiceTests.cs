using Aggregator.Api.Models;
using Aggregator.Api.Services;
using Aggregator.Api.Services.Stats;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Aggregator.Tests;

public class AggregationServiceTests
{
    [Fact]
    public async Task AggregateAsync_CombinesResultsFromClients()
    {
        var mockClientA = new Mock<IApiClient>();
        mockClientA.SetupGet(c => c.Name).Returns("a");
        mockClientA.Setup(c => c.SearchAsync(It.IsAny<string>(), default)).ReturnsAsync(new[]
        {
            new AggregatedItem { Source = "a", Title = "A1" }
        });

        var mockClientB = new Mock<IApiClient>();
        mockClientB.SetupGet(c => c.Name).Returns("b");
        mockClientB.Setup(c => c.SearchAsync(It.IsAny<string>(), default)).ReturnsAsync(new[]
        {
            new AggregatedItem { Source = "b", Title = "B1" }
        });

        var clients = new[] { mockClientA.Object, mockClientB.Object };
        var cache = new MemoryCache(new MemoryCacheOptions());
        var stats = new RequestStatistics();
        var svc = new AggregationService(clients, cache, stats, NullLogger<AggregationService>.Instance);

        var results = (await svc.AggregateAsync("test")).ToList();

        Assert.Contains(results, r => r.Title == "A1");
        Assert.Contains(results, r => r.Title == "B1");
        Assert.Equal(1, stats.TotalRequests);
    }

    [Fact]
    public async Task AggregateAsync_UsesCache_OnRepeatedCalls()
    {
        var mockClient = new Mock<IApiClient>();
        mockClient.SetupGet(c => c.Name).Returns("c");
        mockClient.Setup(c => c.SearchAsync(It.IsAny<string>(), default)).ReturnsAsync(new[]
        {
            new AggregatedItem { Source = "c", Title = "C1" }
        });

        var clients = new[] { mockClient.Object };
        var cache = new MemoryCache(new MemoryCacheOptions());
        var stats = new RequestStatistics();
        var svc = new AggregationService(clients, cache, stats, NullLogger<AggregationService>.Instance);

        var first = (await svc.AggregateAsync("x")).ToList();
        var second = (await svc.AggregateAsync("x")).ToList();

        Assert.Equal(2, stats.TotalRequests);      // increments every call
        Assert.True(stats.CacheHits >= 1);        // cache was hit at least once
    }
}
