using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ForexAIAutomation.Infrastructure.MarketData;

/// <summary>
/// Generates synthetic OHLCV candles using a random-walk process.
/// Serves as a drop-in replacement until a real market data adapter is wired.
/// </summary>
public sealed class SimulatedMarketDataProvider : IMarketDataProvider
{
    private readonly ILogger<SimulatedMarketDataProvider> _logger;
    private readonly Random _random = new();

    public SimulatedMarketDataProvider(ILogger<SimulatedMarketDataProvider> logger)
    {
        _logger = logger;
    }

    public Task<IReadOnlyList<PriceBar>> GetHistoricalBarsAsync(
        TradingSymbol symbol,
        TimeSpan granularity,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        var bars = GenerateSeries(symbol, granularity, start, end);
        _logger.LogWarning("Using simulated historical data for {Symbol} ({Count} points).", symbol, bars.Count);
        return Task.FromResult<IReadOnlyList<PriceBar>>(bars);
    }

    public Task<PriceBar?> GetLatestBarAsync(
        TradingSymbol symbol,
        TimeSpan granularity,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var bar = GenerateBar(symbol, now - granularity, now);
        return Task.FromResult<PriceBar?>(bar);
    }

    private List<PriceBar> GenerateSeries(TradingSymbol symbol, TimeSpan granularity, DateTimeOffset start, DateTimeOffset end)
    {
        var bars = new List<PriceBar>();
        var currentTime = start;
        var price = GetSeedPrice(symbol);

        while (currentTime < end)
        {
            var nextTime = currentTime + granularity;
            price = NextPrice(price);
            bars.Add(CreateBar(symbol, currentTime, nextTime, price));
            currentTime = nextTime;
        }

        return bars;
    }

    private PriceBar GenerateBar(TradingSymbol symbol, DateTimeOffset start, DateTimeOffset end)
    {
        var price = NextPrice(GetSeedPrice(symbol));
        return CreateBar(symbol, start, end, price);
    }

    private PriceBar CreateBar(TradingSymbol symbol, DateTimeOffset start, DateTimeOffset end, decimal close)
    {
        // Generates a small variation for OHLC values.
        var high = close * (1 + (decimal)_random.NextDouble() * 0.001m);
        var low = close * (1 - (decimal)_random.NextDouble() * 0.001m);
        var open = (high + low) / 2;
        var volume = 1_000 + _random.NextDouble() * 500;

        return new PriceBar(symbol, start, end, open, high, low, close, volume);
    }

    private decimal NextPrice(decimal lastPrice)
    {
        var drift = (decimal)(_random.NextDouble() - 0.5) * 0.002m;
        var newPrice = lastPrice * (1 + drift);
        return Math.Max(newPrice, 0.0001m);
    }

    private decimal GetSeedPrice(TradingSymbol symbol) =>
        symbol.Code switch
        {
            "EURUSD" => 1.10m,
            "GBPUSD" => 1.25m,
            "USDJPY" => 150.0m,
            _ => 1.0m
        };
}
