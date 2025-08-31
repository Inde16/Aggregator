using Aggregator.Api.Services;
using Aggregator.Api.Services.Clients;
using Aggregator.Api.Services.Stats;
using Microsoft.Extensions.Caching.Memory;
using Polly;
using Polly.Extensions.Http;
using Microsoft.OpenApi.Models;
using Aggregator.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Aggregator API",
        Version = "v1"
    });
});

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<RequestStatistics>();

builder.Services.AddHttpClient<NewsApiClient>().AddPolicyHandler(GetRetryPolicy());
builder.Services.AddHttpClient<SpotifyApiClient>().AddPolicyHandler(GetRetryPolicy());
builder.Services.AddHttpClient<OpenWeatherClient>().AddPolicyHandler(GetRetryPolicy());
builder.Services.AddScoped<IApiClient>(sp => sp.GetRequiredService<NewsApiClient>());
builder.Services.AddScoped<IApiClient>(sp => sp.GetRequiredService<SpotifyApiClient>());
builder.Services.AddScoped<IApiClient>(sp => sp.GetRequiredService<OpenWeatherClient>());

builder.Services.AddScoped<IAggregationService, AggregationService>();


builder.Services.AddHttpClient<NewsApiClient>()
    .ConfigureHttpClient((sp, client) =>
    {
        client.BaseAddress = new Uri("https://newsapi.org/v2/");
        client.DefaultRequestHeaders.Add("X-Api-Key", sp.GetRequiredService<IConfiguration>()["APIKeys:NewsApiKey"]);
    })
    .AddPolicyHandler(GetRetryPolicy());

builder.Services.AddHttpClient<SpotifyApiClient>()
    .AddPolicyHandler(GetRetryPolicy());

builder.Services.AddHttpClient<OpenWeatherClient>()
    .ConfigureHttpClient((sp, client) =>
    {
        client.BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/");
        client.DefaultRequestHeaders.Add("X-Api-Key", sp.GetRequiredService<IConfiguration>()["APIKeys:OpenWeatherKey"]);
    })
    .AddPolicyHandler(GetRetryPolicy());

var app = builder.Build();

// Use global error handler
app.UseMiddleware<ErrorHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Aggregator API v1");
    });
}

app.MapControllers();
app.Run();

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
}
