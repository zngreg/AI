namespace ForexAIAutomation.Core.Results;

public sealed record TradeExecutionResult(
    Guid OrderId,
    bool IsSuccess,
    string? ProviderOrderId,
    string? FailureReason);
