using ForexAIAutomation.Core.Models;

namespace ForexAIAutomation.Core.Interfaces;

public interface IRiskManager
{
    TradeOrder? BuildOrder(TradeSignal signal, PortfolioSnapshot portfolio);
}
