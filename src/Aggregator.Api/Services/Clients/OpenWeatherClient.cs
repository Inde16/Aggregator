using Aggregator.Api.Models;
using static System.Net.WebRequestMethods;

namespace Aggregator.Api.Services.Clients
{
    public class OpenWeatherClient : IApiClient
    {
        private readonly HttpClient _http;
        private readonly string? _apiKey;
        private readonly ILogger<OpenWeatherClient> _logger;
        public string Name => "openweather";

        public OpenWeatherClient( HttpClient http , IConfiguration config , ILogger<OpenWeatherClient> logger)
        {
            _http = http;
            _apiKey = config["APIKeys:OpenWeatherKey"];
            _http.BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/");
            _logger = logger;
        }

        public async Task<IEnumerable<AggregatedItem>> SearchAsync(string query, CancellationToken ct = default)
        {
            // For the weather API we'll interpret query as city name
            if (string.IsNullOrEmpty(_apiKey)) return Enumerable.Empty<AggregatedItem>();
            try
            {
                var resp = await _http.GetFromJsonAsync<WeatherResponse>($"weather?q={Uri.EscapeDataString(query)}&appid={_apiKey}&units=metric", ct);
                if (resp == null) return Enumerable.Empty<AggregatedItem>();
                var item = new AggregatedItem
                {
                    Source = Name,
                    Title = $"Weather in {resp.name}",
                    Description = resp.weather?.FirstOrDefault()?.description,
                    Score = resp.main?.temp
                };
                return new[] { item };
            }
            catch(Exception ex)
            {
                _logger.LogError(ex.Message);
                return Enumerable.Empty<AggregatedItem>();
            }
        }
        private record WeatherResponse(string name, List<Weather>? weather, Main? main);
        private record Weather(string? description);
        private record Main(double temp);
    }
}
