using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Interfaces;

public interface IMarketDataProvider
{
    Task<IReadOnlyList<PriceBar>> GetHistoricalBarsAsync(
        TradingSymbol symbol,
        TimeSpan granularity,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken);

    Task<PriceBar?> GetLatestBarAsync(
        TradingSymbol symbol,
        TimeSpan granularity,
        CancellationToken cancellationToken);
}
