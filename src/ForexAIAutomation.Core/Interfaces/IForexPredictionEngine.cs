using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.Results;
using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Interfaces;

public interface IForexPredictionEngine
{
    Task InitializeAsync(CancellationToken cancellationToken);

    Task<PredictionResult> PredictAsync(
        TradingSymbol symbol,
        IReadOnlyList<PriceBar> context,
        CancellationToken cancellationToken);
}
