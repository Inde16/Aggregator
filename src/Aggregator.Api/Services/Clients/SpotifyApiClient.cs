using Aggregator.Api.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace Aggregator.Api.Services.Clients;

public class SpotifyApiClient : IApiClient
{
    private readonly HttpClient _http;
    private readonly string? _clientId;
    private readonly string? _clientSecret;
    private readonly ILogger<SpotifyApiClient> _logger;
    public string Name => "spotify";

    public SpotifyApiClient(HttpClient http, IConfiguration config , ILogger<SpotifyApiClient> logger)
    {
        _http = http;
        _clientId = config["APIKeys:SpotifyClientId"];
        _clientSecret = config["APIKeys:SpotifyClientSecret"];
        _http.BaseAddress = new Uri("https://api.spotify.com/v1/");
        _logger = logger;
    }


    private async Task<string?> GetTokenAsync(CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_clientSecret)) return null;
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_clientId}:{_clientSecret}"));
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);
        var body = new FormUrlEncodedContent(new [] { new KeyValuePair<string,string>("grant_type","client_credentials")});
        try
        {
            var resp = await client.PostAsync("https://accounts.spotify.com/api/token", body, ct);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadFromJsonAsync<SpotifyTokenResponse>(cancellationToken: ct);
            return json?.access_token;
        }
        catch
        {
            return null;
        }
    }

    public async Task<IEnumerable<AggregatedItem>> SearchAsync(string query, CancellationToken ct = default)
    {
        var token = await GetTokenAsync(ct);
        if (token == null) return Enumerable.Empty<AggregatedItem>();
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            var resp = await _http.GetFromJsonAsync<SpotifySearchResponse>($"search?q={Uri.EscapeDataString(query)}&type=track,artist&limit=5", ct);
            var items = new List<AggregatedItem>();
            if (resp?.tracks?.items != null)
            {
                items.AddRange(resp.tracks.items.Select(t => new AggregatedItem {
                    Source = Name,
                    Title = t.name ?? string.Empty,
                    Description = t.artists != null ? string.Join(", ", t.artists.Select(a => a.name)) : null,
                    Url = t.external_urls?.spotify,
                    Score = null
                }));
            }
            return items;
        }
        catch (Exception ex) 
        {
            _logger.LogError(ex.Message);
            return Enumerable.Empty<AggregatedItem>();
        }
    }

    private record SpotifyTokenResponse(string access_token);
    private record SpotifySearchResponse(Tracks? tracks);
    private record Tracks(List<TrackItem>? items);
    private record TrackItem(string? name, List<Artist>? artists, ExternalUrls? external_urls);
    private record Artist(string? name);
    private record ExternalUrls(string? spotify);
}
