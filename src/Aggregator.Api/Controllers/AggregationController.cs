using Aggregator.Api.Models;
using Aggregator.Api.Services;
using Aggregator.Api.Services.Stats;
using Microsoft.AspNetCore.Mvc;

namespace Aggregator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AggregationController : ControllerBase
{
    private readonly IAggregationService _agg;
    private readonly RequestStatistics _stats;
    private readonly ILogger<AggregationController> _logger;

    public AggregationController(IAggregationService agg, RequestStatistics stats, ILogger<AggregationController> logger)
    {
        _agg = agg;
        _stats = stats;
        _logger = logger;

    }

    /// <summary>
    /// GET /api/aggregation?query=...&sortBy=date
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string query, [FromQuery] string? sortBy = null, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                _logger.LogWarning("Invalid request: missing query parameter.");
                return BadRequest(new { error = "query required" });
            }

            _logger.LogInformation("Received aggregation request for query={Query}, sortBy={SortBy}", query, sortBy);

            var items = await _agg.AggregateAsync(query, sortBy, ct);

            return Ok(new { items, stats = new { _stats.TotalRequests, _stats.CacheHits } });
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }

    }

    [HttpGet("test-error")]
    public IActionResult TestError()
    {
        throw new Exception("This is an exception");
    }
}
