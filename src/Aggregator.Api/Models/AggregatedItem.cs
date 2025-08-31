namespace Aggregator.Api.Models;

public class AggregatedItem
{
    public string Source { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? Url { get; set; }
    public double? Score { get; set; } 
}
