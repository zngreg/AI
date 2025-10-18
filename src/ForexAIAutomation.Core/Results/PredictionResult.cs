using ForexAIAutomation.Core.Enums;

namespace ForexAIAutomation.Core.Results;

public sealed record PredictionResult(
    SignalType SuggestedSignal,
    decimal Confidence,
    decimal ExpectedReturn,
    decimal ExpectedDrawdown,
    TimeSpan Horizon,
    IReadOnlyDictionary<string, float> FeatureContributions);
