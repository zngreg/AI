using ForexAIAutomation.Core.Enums;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.ValueObjects;
using ForexAIAutomation.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace ForexAIAutomation.TradingBot;

public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IMarketDataProvider _marketDataProvider;
    private readonly IForexPredictionEngine _predictionEngine;
    private readonly IRiskManager _riskManager;
    private readonly ITradeExecutor _tradeExecutor;
    private readonly TradingBotSettings _settings;

    public Worker(
        IMarketDataProvider marketDataProvider,
        IForexPredictionEngine predictionEngine,
        IRiskManager riskManager,
        ITradeExecutor tradeExecutor,
        IOptions<TradingBotSettings> options,
        ILogger<Worker> logger)
    {
        _marketDataProvider = marketDataProvider;
        _predictionEngine = predictionEngine;
        _riskManager = riskManager;
        _tradeExecutor = tradeExecutor;
        _logger = logger;
        _settings = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _predictionEngine.InitializeAsync(stoppingToken);

        var symbols = _settings.GetTradingSymbols();
        if (symbols.Count == 0)
        {
            _logger.LogWarning("No trading symbols configured. Update appsettings.json.");
            return;
        }

        _logger.LogInformation(
            "Trading bot started in {Mode} mode for symbols: {Symbols}",
            _settings.ExecutionMode,
            string.Join(", ", symbols));

        while (!stoppingToken.IsCancellationRequested)
        {
            foreach (var symbol in symbols)
            {
                try
                {
                    await ProcessSymbolAsync(symbol, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Processing loop failed for {Symbol}", symbol);
                }
            }

            try
            {
                await Task.Delay(_settings.PricePollingInterval, stoppingToken);
            }
            catch (TaskCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // graceful shutdown
            }
        }
    }

    private async Task ProcessSymbolAsync(TradingSymbol symbol, CancellationToken cancellationToken)
    {
        var granularity = _settings.PricePollingInterval;
        var end = DateTimeOffset.UtcNow;
        var start = end - TimeSpan.FromTicks(granularity.Ticks * _settings.LookbackCandles);

        var history = await _marketDataProvider.GetHistoricalBarsAsync(symbol, granularity, start, end, cancellationToken);
        if (history.Count < 2)
        {
            _logger.LogWarning("Insufficient history ({Count}) for {Symbol}.", history.Count, symbol);
            return;
        }

        var prediction = await _predictionEngine.PredictAsync(symbol, history, cancellationToken);
        LogPrediction(symbol, prediction);

        var latestBar = history[^1];
        var signal = CreateTradeSignal(symbol, prediction, latestBar);

        if (signal.Type is SignalType.Hold)
        {
            return;
        }

        var portfolio = BuildMockPortfolio();
        var order = _riskManager.BuildOrder(signal, portfolio);
        if (order is null)
        {
            _logger.LogInformation("Risk manager declined order for {Symbol}.", symbol);
            return;
        }

        var execution = await _tradeExecutor.ExecuteAsync(order, cancellationToken);
        if (execution.IsSuccess)
        {
            _logger.LogInformation("Executed order {OrderId} ({ProviderOrderId}) for {Symbol}.",
                execution.OrderId, execution.ProviderOrderId, symbol);
        }
        else
        {
            _logger.LogWarning("Order {OrderId} failed: {Reason}", execution.OrderId, execution.FailureReason);
        }
    }

    private static TradeSignal CreateTradeSignal(TradingSymbol symbol, Core.Results.PredictionResult prediction, PriceBar bar)
    {
        var stopDistance = prediction.ExpectedDrawdown == 0 ? bar.Close * 0.001m : prediction.ExpectedDrawdown;

        decimal? stopLoss = prediction.SuggestedSignal switch
        {
            SignalType.EnterLong => bar.Close - stopDistance,
            SignalType.EnterShort => bar.Close + stopDistance,
            _ => null
        };

        var takeProfitDistance = Math.Max(stopDistance * 2, Math.Abs(prediction.ExpectedReturn));
        decimal? takeProfit = prediction.SuggestedSignal switch
        {
            SignalType.EnterLong => bar.Close + takeProfitDistance,
            SignalType.EnterShort => bar.Close - takeProfitDistance,
            _ => null
        };

        return new TradeSignal(
            Symbol: symbol,
            Type: prediction.SuggestedSignal,
            Confidence: prediction.Confidence,
            ExpectedReturn: prediction.ExpectedReturn,
            Price: bar.Close,
            SuggestedStopLoss: stopLoss,
            SuggestedTakeProfit: takeProfit,
            Horizon: prediction.Horizon,
            GeneratedAt: DateTimeOffset.UtcNow);
    }

    private static PortfolioSnapshot BuildMockPortfolio() =>
        new(
            CapturedAt: DateTimeOffset.UtcNow,
            Balance: 100_000m,
            Equity: 100_000m,
            MarginUsed: 0,
            OpenPositions: Array.Empty<OpenPosition>());

    private void LogPrediction(TradingSymbol symbol, Core.Results.PredictionResult prediction)
    {
        _logger.LogInformation(
            "Prediction for {Symbol}: Signal={Signal} Confidence={Confidence:F2} ExpectedReturn={Return:P4}",
            symbol,
            prediction.SuggestedSignal,
            prediction.Confidence,
            prediction.ExpectedReturn);
    }
}
