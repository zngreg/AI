namespace ForexAIAutomation.ML.Models;

public sealed class FeatureRow
{
    public string Symbol { get; set; } = string.Empty;
    public float PriceChange { get; set; }
    public float HighLowRange { get; set; }
    public float Body { get; set; }
    public float VolumeChange { get; set; }
    public float Label { get; set; }
}
