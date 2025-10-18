using ForexAIAutomation.Core.Enums;
using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Models;

public sealed record TradeSignal(
    TradingSymbol Symbol,
    SignalType Type,
    decimal Confidence,
    decimal ExpectedReturn,
    decimal Price,
    decimal? SuggestedStopLoss,
    decimal? SuggestedTakeProfit,
    TimeSpan Horizon,
    DateTimeOffset GeneratedAt);
