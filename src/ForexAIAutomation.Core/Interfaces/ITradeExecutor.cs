using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.Results;

namespace ForexAIAutomation.Core.Interfaces;

public interface ITradeExecutor
{
    Task<TradeExecutionResult> ExecuteAsync(TradeOrder order, CancellationToken cancellationToken);
}
