using ForexAIAutomation.Core.Enums;
using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Models;

public sealed record TradeOrder(
    Guid Id,
    TradingSymbol Symbol,
    TradeDirection Direction,
    decimal Units,
    decimal EntryPrice,
    decimal? StopLoss,
    decimal? TakeProfit,
    DateTimeOffset CreatedAt);
