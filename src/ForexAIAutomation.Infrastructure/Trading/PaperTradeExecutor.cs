using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.Results;
using Microsoft.Extensions.Logging;

namespace ForexAIAutomation.Infrastructure.Trading;

/// <summary>
/// Emulates trade execution and logs intended orders.
/// Replace with a concrete broker adapter for live trading.
/// </summary>
public sealed class PaperTradeExecutor : ITradeExecutor
{
    private readonly ILogger<PaperTradeExecutor> _logger;

    public PaperTradeExecutor(ILogger<PaperTradeExecutor> logger)
    {
        _logger = logger;
    }

    public Task<TradeExecutionResult> ExecuteAsync(TradeOrder order, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Paper trade => {Direction} {Units} {Symbol} @ {EntryPrice}. SL {StopLoss} TP {TakeProfit}",
            order.Direction,
            order.Units,
            order.Symbol,
            order.EntryPrice,
            order.StopLoss,
            order.TakeProfit);

        return Task.FromResult(new TradeExecutionResult(
            order.Id,
            true,
            ProviderOrderId: $"paper-{order.Id}",
            FailureReason: null));
    }
}
