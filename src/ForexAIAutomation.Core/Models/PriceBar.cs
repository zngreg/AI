using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Models;

/// <summary>
/// Aggregated OHLCV data for a trading symbol.
/// </summary>
public sealed record PriceBar(
    TradingSymbol Symbol,
    DateTimeOffset OpenTime,
    DateTimeOffset CloseTime,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    double Volume);
