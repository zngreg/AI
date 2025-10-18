using ForexAIAutomation.Core.Enums;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ForexAIAutomation.Infrastructure.Risk;

/// <summary>
/// Basic position sizing that risks a fixed percentage of equity per trade.
/// </summary>
public sealed class FixedFractionalRiskManager : IRiskManager
{
    private readonly TradingBotSettings _settings;
    private readonly ILogger<FixedFractionalRiskManager> _logger;

    public FixedFractionalRiskManager(
        IOptions<TradingBotSettings> options,
        ILogger<FixedFractionalRiskManager> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public TradeOrder? BuildOrder(TradeSignal signal, PortfolioSnapshot portfolio)
    {
        if (signal.Type is SignalType.Hold || signal.Confidence <= 0)
        {
            return null;
        }

        var riskAmount = portfolio.Equity * (_settings.MaxPortfolioRiskPercent / 100m);
        if (riskAmount <= 0)
        {
            _logger.LogWarning("Risk amount is non-positive, skipping signal.");
            return null;
        }

        var stopDistance = signal.SuggestedStopLoss.HasValue
            ? Math.Abs(signal.Price - signal.SuggestedStopLoss.Value)
            : signal.Price * 0.001m; // fallback: 10 pip equivalent.

        if (stopDistance <= 0)
        {
            _logger.LogWarning("Stop distance is zero, skipping signal.");
            return null;
        }

        var units = Math.Min(riskAmount / stopDistance, _settings.MaxExposurePerSymbol);
        if (units <= 0)
        {
            return null;
        }

        var direction = signal.Type is SignalType.EnterLong ? TradeDirection.Long : TradeDirection.Short;
        var stopLoss = signal.SuggestedStopLoss ?? CalculateStopLoss(signal, direction, stopDistance);
        var takeProfit = signal.SuggestedTakeProfit ?? CalculateTakeProfit(signal, direction, stopDistance);

        return new TradeOrder(
            Id: Guid.NewGuid(),
            Symbol: signal.Symbol,
            Direction: direction,
            Units: decimal.Round(units, 2),
            EntryPrice: signal.Price,
            StopLoss: stopLoss,
            TakeProfit: takeProfit,
            CreatedAt: DateTimeOffset.UtcNow);
    }

    private static decimal? CalculateStopLoss(TradeSignal signal, TradeDirection direction, decimal stopDistance) =>
        direction == TradeDirection.Long
            ? signal.Price - stopDistance
            : signal.Price + stopDistance;

    private static decimal? CalculateTakeProfit(TradeSignal signal, TradeDirection direction, decimal stopDistance)
    {
        var reward = stopDistance * 2;
        return direction == TradeDirection.Long
            ? signal.Price + reward
            : signal.Price - reward;
    }
}
