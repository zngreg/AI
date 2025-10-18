using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Infrastructure.Configuration;
using ForexAIAutomation.Infrastructure.MarketData;
using ForexAIAutomation.Infrastructure.Risk;
using ForexAIAutomation.Infrastructure.Trading;
using ForexAIAutomation.ML.FeatureEngineering;
using ForexAIAutomation.ML.Options;
using ForexAIAutomation.ML.Services;
using ForexAIAutomation.ML.Training;
using ForexAIAutomation.TradingBot;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<TradingBotSettings>()
    .Bind(builder.Configuration.GetSection("TradingBotSettings"))
    .ValidateDataAnnotations();

builder.Services.AddOptions<ModelStorageOptions>()
    .Bind(builder.Configuration.GetSection("ModelStorage"));

builder.Services.AddSingleton<FeatureEngineeringService>();
builder.Services.AddSingleton<IForexPredictionEngine, ForexPredictionEngine>();
builder.Services.AddSingleton<IMarketDataProvider, SimulatedMarketDataProvider>();
builder.Services.AddSingleton<ITradeExecutor, PaperTradeExecutor>();
builder.Services.AddSingleton<IRiskManager, FixedFractionalRiskManager>();
builder.Services.AddSingleton<IModelTrainer, ForexModelTrainer>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();
