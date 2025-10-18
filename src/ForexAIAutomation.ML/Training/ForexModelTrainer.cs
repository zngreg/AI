using System.Globalization;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Requests;
using ForexAIAutomation.Core.Results;
using ForexAIAutomation.ML.Models;
using ForexAIAutomation.ML.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML;

namespace ForexAIAutomation.ML.Training;

public sealed class ForexModelTrainer : IModelTrainer
{
    private readonly ILogger<ForexModelTrainer> _logger;
    private readonly MLContext _mlContext;
    private readonly ModelStorageOptions _modelOptions;

    public ForexModelTrainer(
        IOptions<ModelStorageOptions> options,
        ILogger<ForexModelTrainer> logger)
    {
        _logger = logger;
        _modelOptions = options.Value;
        _mlContext = new MLContext(seed: 42);
    }

    public Task<ModelTrainingResult> TrainAsync(ModelTrainingRequest request, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(request.DataDirectory))
        {
            throw new DirectoryNotFoundException($"Data directory '{request.DataDirectory}' was not found.");
        }

        var csvFiles = Directory.EnumerateFiles(request.DataDirectory, "*.csv", SearchOption.TopDirectoryOnly).ToArray();
        if (csvFiles.Length == 0)
        {
            throw new FileNotFoundException($"No CSV files were found in '{request.DataDirectory}'. Provide feature-engineered datasets.");
        }

        var rows = new List<FeatureRow>();
        foreach (var file in csvFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogInformation("Loading training data from {File}", file);
            rows.AddRange(ReadRows(file));
        }

        if (rows.Count == 0)
        {
            throw new InvalidOperationException("Training dataset is empty.");
        }

        var dataView = _mlContext.Data.LoadFromEnumerable(rows);
        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);

        var pipeline = _mlContext.Transforms.Categorical.OneHotEncoding(
                outputColumnName: "SymbolEncoded",
                inputColumnName: nameof(FeatureRow.Symbol))
            .Append(_mlContext.Transforms.Concatenate(
                "Features",
                "SymbolEncoded",
                nameof(FeatureRow.PriceChange),
                nameof(FeatureRow.HighLowRange),
                nameof(FeatureRow.Body),
                nameof(FeatureRow.VolumeChange)))
            .Append(_mlContext.Transforms.NormalizeMinMax("Features"))
            .Append(_mlContext.Regression.Trainers.FastForest());

        _logger.LogInformation("Training regression model...");
        var model = pipeline.Fit(split.TrainSet);

        var predictions = model.Transform(split.TestSet);
        var metrics = _mlContext.Regression.Evaluate(predictions);

        Directory.CreateDirectory(_modelOptions.ModelDirectory);
        var modelPath = _modelOptions.GetModelPath();

        using (var fileStream = File.Create(modelPath))
        {
            _mlContext.Model.Save(model, split.TrainSet.Schema, fileStream);
        }

        _logger.LogInformation("Model saved to {ModelPath}", modelPath);

        return Task.FromResult(new ModelTrainingResult(
            ModelPath: modelPath,
            RootMeanSquaredError: metrics.RootMeanSquaredError,
            MeanAbsoluteError: metrics.MeanAbsoluteError,
            R2: metrics.RSquared,
            TrainedAt: DateTimeOffset.UtcNow));
    }

    private static IEnumerable<FeatureRow> ReadRows(string path)
    {
        var lines = File.ReadLines(path).Skip(1); // skip header
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = line.Split(',', StringSplitOptions.TrimEntries);
            if (columns.Length < 6)
            {
                continue;
            }

            yield return new FeatureRow
            {
                Symbol = columns[0],
                PriceChange = ParseFloat(columns[1]),
                HighLowRange = ParseFloat(columns[2]),
                Body = ParseFloat(columns[3]),
                VolumeChange = ParseFloat(columns[4]),
                Label = ParseFloat(columns[5])
            };
        }
    }

    private static float ParseFloat(string value) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : 0f;
}
