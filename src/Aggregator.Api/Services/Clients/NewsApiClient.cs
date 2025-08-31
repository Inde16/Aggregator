using Aggregator.Api.Models;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aggregator.Api.Services.Clients;

public class NewsApiClient : IApiClient
{
    private readonly HttpClient _http;
    private readonly string? _apiKey;
    private readonly ILogger<NewsApiClient> _logger;
    public string Name => "newsapi";

    public NewsApiClient(HttpClient http, IConfiguration config, ILogger<NewsApiClient> logger)
    {
        _http = http;
        _apiKey = config["APIKeys:NewsApiKey"];
        _http.BaseAddress = new Uri("https://newsapi.org/v2/");
        _logger = logger;
    }

    public async Task<IEnumerable<AggregatedItem>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(_apiKey))
            return Enumerable.Empty<AggregatedItem>();

        _http.DefaultRequestHeaders.Add("User-Agent", "AggregatorClient");


        var url = $"everything?q={Uri.EscapeDataString(query)}&pageSize=10&apiKey={_apiKey}";
        try
        {
            var resp = await _http.GetFromJsonAsync<NewsApiResponse>(url, ct);
            if (resp?.Articles == null) return Enumerable.Empty<AggregatedItem>();
            return resp.Articles.Select(a => new AggregatedItem
            {
                Source = Name,
                Title = a.Title ?? string.Empty,
                Description = a.Description,
                PublishedAt = a.PublishedAt,
                Url = a.Url,
                Score = 0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return Enumerable.Empty<AggregatedItem>();
        }
    }


    private record NewsApiResponse(
    [property: JsonPropertyName("articles")] List<NewsArticle>? Articles
);
    private record NewsArticle(
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("publishedAt")] DateTime? PublishedAt,
    [property: JsonPropertyName("url")] string? Url
);
}
