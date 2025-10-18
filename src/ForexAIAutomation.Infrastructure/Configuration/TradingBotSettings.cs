using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Infrastructure.Configuration;

public sealed class TradingBotSettings
{
    public List<string> Symbols { get; init; } = new();
    public TimeSpan PricePollingInterval { get; init; } = TimeSpan.FromMinutes(1);
    public TimeSpan PredictionWindow { get; init; } = TimeSpan.FromMinutes(15);
    public decimal MaxExposurePerSymbol { get; init; } = 10_000m;
    public decimal MaxPortfolioRiskPercent { get; init; } = 2m;
    public int LookbackCandles { get; init; } = 120;
    public string ExecutionMode { get; init; } = "Simulated";

    public IReadOnlyCollection<TradingSymbol> GetTradingSymbols() =>
        Symbols.Select(TradingSymbol.Parse).ToArray();
}
