# Forex AI Automation Architecture

## Solution layout

- `src/ForexAIAutomation.Core` – Domain entities, contracts, and shared abstractions that describe market data, trade orders, and AI interactions. The project stays framework-agnostic so it can be reused in other apps.
- `src/ForexAIAutomation.Infrastructure` – External integrations such as market data ingestion, trade execution adapters, and persistence providers. Implementations depend on `Core` only.
- `src/ForexAIAutomation.ML` – Machine learning orchestration built with ML.NET. Includes feature engineering, model training, evaluation, and real-time prediction services. Depends on `Core`.
- `src/ForexAIAutomation.TradingBot` – Background worker host that wires dependencies, schedules data collection, requests predictions, and executes trades via the infrastructure adapters.

## High-level flow

1. **Market data ingestion**  
   `IMarketDataProvider` fetches historical and live candles for configured forex symbols. The infrastructure layer will expose concrete providers (e.g., REST/WS adapters). Data is normalized into `PriceBar` aggregates for downstream consumers.

2. **Feature engineering & predictions**  
   The ML project maps normalized data into feature vectors, trains regression/time-series models (AutoML or custom pipelines), and exposes `IForexPredictionEngine`. The engine predicts direction, expected return, and confidence interval.

3. **Signal generation & risk management**  
   The prediction engine feeds a strategy coordinator in the bot host. `IRiskManager` enforces exposure limits, stop-loss/take-profit boundaries, and position sizing given the latest account snapshot.

4. **Trade execution & monitoring**  
   Approved signals are converted into `TradeOrder` records and dispatched via `ITradeExecutor` implementations. Execution responses and error handling flow through the core abstractions, enabling resilient retries and audit logging.

5. **Continuous learning loop**  
   A background training job periodically writes fresh market data to the dataset store and retrains the model. Metadata (metrics, parameters) is persisted for drift detection.

## AI/ML roadmap

- **MVP** – Gradient boosted regression / forecasting with ML.NET, features derived from OHLCV candles and technical indicators. Batched retraining driven by configuration.
- **Next steps** – Experiment with deep learning (ONNX integration), reinforcement learning for position management, and distributed hyper-parameter sweeps via Azure ML or custom job runners.

## Non-functional goals

- Configuration-driven symbols, intervals, and API credentials (`appsettings.json` + user secrets).
- Observable via structured logging; future work can add metrics exporters and alerting hooks.
- Clean separation of concerns allows swapping any provider or strategy without touching other layers.

## Available integrations

- **Simulated (default)** – Random-walk market data with a paper-trade executor for offline experimentation.
- **OANDA REST** – Real broker connectivity added under `Infrastructure/Brokers/Oanda`. Enables live/practice-account candles and order placement when `TradingBotSettings.ExecutionMode` is set to `Oanda` and credentials are supplied under `BrokerIntegrations:Oanda`.

## Testing strategy

- Unit test projects per layer (not yet scaffolded) for domain rules and ML pipelines.
- Integration tests that fake external APIs to ensure adapters parse responses correctly.
- Backtesting harness to validate strategies across historical periods before enabling live trading.
