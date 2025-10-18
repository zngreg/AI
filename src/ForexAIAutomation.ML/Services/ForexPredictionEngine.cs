using ForexAIAutomation.Core.Enums;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.Results;
using ForexAIAutomation.Core.ValueObjects;
using ForexAIAutomation.ML.FeatureEngineering;
using ForexAIAutomation.ML.Models;
using ForexAIAutomation.ML.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML;

namespace ForexAIAutomation.ML.Services;

public sealed class ForexPredictionEngine : IForexPredictionEngine
{
    private readonly ILogger<ForexPredictionEngine> _logger;
    private readonly FeatureEngineeringService _featureEngineering;
    private readonly ModelStorageOptions _modelOptions;
    private readonly MLContext _mlContext;

    private ITransformer? _model;
    private PredictionEngine<FeatureRow, PredictionOutput>? _predictionEngine;

    public ForexPredictionEngine(
        FeatureEngineeringService featureEngineering,
        IOptions<ModelStorageOptions> options,
        ILogger<ForexPredictionEngine> logger)
    {
        _featureEngineering = featureEngineering;
        _logger = logger;
        _modelOptions = options.Value;
        _mlContext = new MLContext(seed: 42);
    }

    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        var modelPath = _modelOptions.GetModelPath();
        if (!File.Exists(modelPath))
        {
            _logger.LogWarning("Prediction model not found at {ModelPath}. Falling back to heuristic predictions.", modelPath);
            return Task.CompletedTask;
        }

        try
        {
            using var stream = File.OpenRead(modelPath);
            _model = _mlContext.Model.Load(stream, out _);
            _predictionEngine = _mlContext.Model.CreatePredictionEngine<FeatureRow, PredictionOutput>(_model);
            _logger.LogInformation("Loaded prediction model from {ModelPath}.", modelPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load model from {ModelPath}. Using heuristic predictions.", modelPath);
            _model = null;
            _predictionEngine = null;
        }

        return Task.CompletedTask;
    }

    public Task<PredictionResult> PredictAsync(
        TradingSymbol symbol,
        IReadOnlyList<PriceBar> context,
        CancellationToken cancellationToken)
    {
        if (context.Count == 0)
        {
            throw new ArgumentException("Prediction context cannot be empty.", nameof(context));
        }

        var features = _featureEngineering.BuildFeatureRows(context);
        var latestFeature = features.LastOrDefault();

        if (latestFeature is null)
        {
            return Task.FromResult(BuildHeuristicResult(symbol, context));
        }

        if (_predictionEngine is null)
        {
            return Task.FromResult(BuildHeuristicResult(symbol, context));
        }

        var output = _predictionEngine.Predict(latestFeature);
        var signal = output.Score switch
        {
            > 0.0001f => SignalType.EnterLong,
            < -0.0001f => SignalType.EnterShort,
            _ => SignalType.Hold
        };

        var horizon = TimeSpan.FromMinutes(15);
        var confidence = Math.Min((decimal)Math.Abs(output.Score) * 100m, 100m);

        return Task.FromResult(new PredictionResult(
            SuggestedSignal: signal,
            Confidence: confidence,
            ExpectedReturn: (decimal)output.Score,
            ExpectedDrawdown: Math.Abs((decimal)output.Score) / 2,
            Horizon: horizon,
            FeatureContributions: new Dictionary<string, float>
            {
                { nameof(FeatureRow.PriceChange), latestFeature.PriceChange },
                { nameof(FeatureRow.VolumeChange), latestFeature.VolumeChange },
                { nameof(FeatureRow.HighLowRange), latestFeature.HighLowRange },
                { nameof(FeatureRow.Body), latestFeature.Body }
            }));
    }

    private PredictionResult BuildHeuristicResult(TradingSymbol symbol, IReadOnlyList<PriceBar> context)
    {
        var latest = context[^1];
        var previous = context.Count > 1 ? context[^2] : latest;
        var momentum = (latest.Close - previous.Close) / (previous.Close == 0 ? 1 : previous.Close);

        var signal = momentum switch
        {
            > 0.0005m => SignalType.EnterLong,
            < -0.0005m => SignalType.EnterShort,
            _ => SignalType.Hold
        };

        var confidence = Math.Min(Math.Abs(momentum) * 10_000, 100m);

        return new PredictionResult(
            SuggestedSignal: signal,
            Confidence: confidence,
            ExpectedReturn: momentum,
            ExpectedDrawdown: Math.Abs(momentum) / 2,
            Horizon: TimeSpan.FromMinutes(15),
            FeatureContributions: new Dictionary<string, float>
            {
                { "Momentum", (float)momentum }
            });
    }
}
