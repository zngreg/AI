namespace ForexAIAutomation.Core.Results;

public sealed record ModelTrainingResult(
    string ModelPath,
    double RootMeanSquaredError,
    double MeanAbsoluteError,
    double R2,
    DateTimeOffset TrainedAt);
