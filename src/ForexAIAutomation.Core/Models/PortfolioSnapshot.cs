using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Models;

public sealed record PortfolioSnapshot(
    DateTimeOffset CapturedAt,
    decimal Balance,
    decimal Equity,
    decimal MarginUsed,
    IReadOnlyCollection<OpenPosition> OpenPositions);

public sealed record OpenPosition(
    TradingSymbol Symbol,
    decimal Units,
    decimal AveragePrice,
    decimal UnrealizedPnL);
