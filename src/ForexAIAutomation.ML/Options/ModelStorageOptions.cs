namespace ForexAIAutomation.ML.Options;

public sealed class ModelStorageOptions
{
    public string ModelDirectory { get; init; } = "models";
    public string ModelFileName { get; init; } = "forex-latest.zip";

    public string GetModelPath() => Path.Combine(ModelDirectory, ModelFileName);
}
