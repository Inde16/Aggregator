# .NET 6 API Aggregation Service

This sample project implements an API aggregation service using ASP.NET Core (.NET 6).
It aggregates results from multiple external APIs (NewsAPI, Spotify, OpenWeather) and
exposes a single endpoint to return combined results.

## Features
- Aggregates data from multiple external APIs in parallel.
- Caching using IMemoryCache to reduce redundant calls.
- Simple retry policy using Polly for transient HTTP failures.
- Thread-safe in-memory request statistics (total requests, cache hits, per-client failures).
- Basic sorting and filtering support.
- Unit tests included.

## Setup
1. Install .NET 6 SDK.
2. Set environment variables for API keys:
   - `NEWSAPI_KEY` for NewsAPI.org
   - `SPOTIFY_CLIENT_ID` and `SPOTIFY_CLIENT_SECRET` for Spotify API (client credentials)
   - `OPENWEATHER_KEY` for OpenWeatherMap

3. From the `src/Aggregator.Api` folder run:
   ```
   dotnet run
   ```
   or open the solution in Visual Studio and run.

## Endpoints
- `GET /api/aggregation?query=YOUR_QUERY&sortBy=date`
  - `query` (required): search query or city name (for weather)
  - `sortBy` (optional): `date` or omit for default

Response contains `items` and `stats`.

