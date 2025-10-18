# Forex AI Automation

A .NET 9 worker service that demonstrates a modular forex trading automation system backed by ML.NET for signal generation. The solution contains discrete projects for core domain logic, infrastructure adapters, machine learning, and the hosted trading bot.

## Projects

- `ForexAIAutomation.Core` – domain entities and contracts.
- `ForexAIAutomation.Infrastructure` – market data, trade execution, and risk management adapters.
- `ForexAIAutomation.ML` – feature engineering, training pipeline, and prediction engine.
- `ForexAIAutomation.TradingBot` – worker that orchestrates ingestion, predictions, and trade execution.

## Getting started

1. **Restore dependencies**

   ```bash
   dotnet restore
   ```

   > If restore fails because of offline/air-gapped environments, download the required NuGet packages (`Microsoft.ML`, `Microsoft.ML.AutoML`, `Microsoft.ML.TimeSeries`) when network access is available and restore again.

2. **Configure settings**
   Update `src/ForexAIAutomation.TradingBot/appsettings.json` or user secrets with your broker credentials, preferred symbols, polling interval, and risk preferences. The default configuration uses simulated data and paper trading.

3. **Run the bot**
   ```bash
   dotnet run --project src/ForexAIAutomation.TradingBot
   ```
   The default implementation uses a synthetic market-data generator and paper trading executor so it can run without external dependencies. Replace these adapters with real providers when you are ready to integrate with a broker.

## Training workflow

1. Collect historical OHLCV candles and transform them into feature rows (see `FeatureRow` in the ML project for the expected schema).
2. Save the feature-engineered CSV files in a directory, one row per candle with the target `Label` representing forward returns.
3. Invoke the trainer service (e.g., from a console tool or background job) to produce a model archive:
   ```csharp
   var trainer = serviceProvider.GetRequiredService<IModelTrainer>();
   var request = new ModelTrainingRequest(symbols, TimeSpan.FromHours(12), dataPath);
   await trainer.TrainAsync(request, CancellationToken.None);
   ```
4. Copy the generated model file to the location configured under `ModelStorage` so the prediction engine loads it on startup.

## Next steps

- Replace the simulated market data provider with a real adapter (e.g., REST or WebSocket feed).
- Implement a broker-specific `ITradeExecutor` for live trading or enhanced paper trading/backtesting.
- Add persistence for executed orders, signals, and performance metrics.
- Extend the ML project with automated retraining, hyper-parameter sweeps, and model evaluation dashboards.
- Add unit/integration test projects per layer and CI pipelines.

See `docs/architecture.md` for a deeper dive into the design and roadmap.
