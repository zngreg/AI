using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.ValueObjects;
using ForexAIAutomation.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ForexAIAutomation.Infrastructure.Brokers.Oanda;

public sealed class OandaMarketDataProvider : IMarketDataProvider
{
    public const string HttpClientName = "OandaApi";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<OandaMarketDataProvider> _logger;

    public OandaMarketDataProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<OandaOptions> options,
        ILogger<OandaMarketDataProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;

        var configuredOptions = options.Value;
        if (string.IsNullOrWhiteSpace(configuredOptions.AccessToken) ||
            string.IsNullOrWhiteSpace(configuredOptions.AccountId))
        {
            _logger.LogWarning("OANDA configuration is incomplete. Ensure AccessToken and AccountId are set.");
        }
    }

    public async Task<IReadOnlyList<PriceBar>> GetHistoricalBarsAsync(
        TradingSymbol symbol,
        TimeSpan granularity,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var instrument = ToInstrument(symbol);
        var query = $"granularity={MapGranularity(granularity)}&price=M&from={ToRfc3339(start)}&to={ToRfc3339(end)}";

        var uri = $"v3/instruments/{instrument}/candles?{query}";
        using var response = await client.GetAsync(uri, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to load candles for {Symbol}. Status: {StatusCode}", symbol, response.StatusCode);
            response.EnsureSuccessStatusCode();
        }

        var payload = await response.Content.ReadFromJsonAsync<OandaCandleResponse>(cancellationToken: cancellationToken);
        if (payload?.Candles is null)
        {
            return Array.Empty<PriceBar>();
        }

        return payload.Candles
            .Where(c => c.Complete)
            .Select(c => MapToPriceBar(symbol, granularity, c))
            .ToArray();
    }

    public async Task<PriceBar?> GetLatestBarAsync(
        TradingSymbol symbol,
        TimeSpan granularity,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var instrument = ToInstrument(symbol);
        var query = $"granularity={MapGranularity(granularity)}&price=M&count=1";

        var uri = $"v3/instruments/{instrument}/candles?{query}";
        using var response = await client.GetAsync(uri, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to load latest candle for {Symbol}. Status: {StatusCode}", symbol, response.StatusCode);
            response.EnsureSuccessStatusCode();
        }

        var payload = await response.Content.ReadFromJsonAsync<OandaCandleResponse>(cancellationToken: cancellationToken);
        var candle = payload?.Candles?.LastOrDefault(c => c.Complete);

        return candle is null ? null : MapToPriceBar(symbol, granularity, candle);
    }

    private static PriceBar MapToPriceBar(TradingSymbol symbol, TimeSpan granularity, OandaCandle candle)
    {
        var openTime = DateTimeOffset.Parse(candle.Time, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        var closeTime = openTime + granularity;

        return new PriceBar(
            Symbol: symbol,
            OpenTime: openTime,
            CloseTime: closeTime,
            Open: ParseDecimal(candle.Mid.Open),
            High: ParseDecimal(candle.Mid.High),
            Low: ParseDecimal(candle.Mid.Low),
            Close: ParseDecimal(candle.Mid.Close),
            Volume: candle.Volume);
    }

    private static string ToInstrument(TradingSymbol symbol) => $"{symbol.BaseCurrency}_{symbol.QuoteCurrency}";

    private static string MapGranularity(TimeSpan interval) =>
        interval.TotalMinutes switch
        {
            <= 1 => "M1",
            <= 5 => "M5",
            <= 15 => "M15",
            <= 30 => "M30",
            <= 60 => "H1",
            <= 240 => "H4",
            <= 1440 => "D",
            _ => "D"
        };

    private static string ToRfc3339(DateTimeOffset timestamp) => timestamp.ToUniversalTime().ToString("o");

    private static decimal ParseDecimal(string value) =>
        decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : 0m;

    private sealed record OandaCandleResponse(
        [property: JsonPropertyName("candles")] List<OandaCandle> Candles);

    private sealed record OandaCandle(
        [property: JsonPropertyName("complete")] bool Complete,
        [property: JsonPropertyName("volume")] long Volume,
        [property: JsonPropertyName("time")] string Time,
        [property: JsonPropertyName("mid")] OandaCandlePrice Mid);

    private sealed record OandaCandlePrice(
        [property: JsonPropertyName("o")] string Open,
        [property: JsonPropertyName("h")] string High,
        [property: JsonPropertyName("l")] string Low,
        [property: JsonPropertyName("c")] string Close);
}
