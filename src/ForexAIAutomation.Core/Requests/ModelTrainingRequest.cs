using ForexAIAutomation.Core.ValueObjects;

namespace ForexAIAutomation.Core.Requests;

public sealed record ModelTrainingRequest(
    IReadOnlyCollection<TradingSymbol> Symbols,
    TimeSpan LookbackWindow,
    string DataDirectory);
