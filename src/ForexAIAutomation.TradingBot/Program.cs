using System.Net.Http.Headers;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Infrastructure.Brokers.Oanda;
using ForexAIAutomation.Infrastructure.Configuration;
using ForexAIAutomation.Infrastructure.MarketData;
using ForexAIAutomation.Infrastructure.Risk;
using ForexAIAutomation.Infrastructure.Trading;
using ForexAIAutomation.ML.FeatureEngineering;
using ForexAIAutomation.ML.Options;
using ForexAIAutomation.ML.Services;
using ForexAIAutomation.ML.Training;
using ForexAIAutomation.TradingBot;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<TradingBotSettings>()
    .Bind(builder.Configuration.GetSection("TradingBotSettings"))
    .ValidateDataAnnotations();

builder.Services.AddOptions<ModelStorageOptions>()
    .Bind(builder.Configuration.GetSection("ModelStorage"));

builder.Services.AddOptions<OandaOptions>()
    .Bind(builder.Configuration.GetSection("BrokerIntegrations:Oanda"));

builder.Services.AddHttpClient(OandaMarketDataProvider.HttpClientName, (sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<OandaOptions>>().Value;
    client.BaseAddress = options.GetBaseUri();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.AccessToken);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});

builder.Services.AddSingleton<FeatureEngineeringService>();
builder.Services.AddSingleton<IForexPredictionEngine, ForexPredictionEngine>();
builder.Services.AddSingleton<SimulatedMarketDataProvider>();
builder.Services.AddSingleton<PaperTradeExecutor>();
builder.Services.AddSingleton<OandaMarketDataProvider>();
builder.Services.AddSingleton<OandaTradeExecutor>();

builder.Services.AddSingleton<IMarketDataProvider>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<TradingBotSettings>>().Value;
    return string.Equals(settings.ExecutionMode, "Oanda", StringComparison.OrdinalIgnoreCase)
        ? sp.GetRequiredService<OandaMarketDataProvider>()
        : sp.GetRequiredService<SimulatedMarketDataProvider>();
});

builder.Services.AddSingleton<ITradeExecutor>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<TradingBotSettings>>().Value;
    return string.Equals(settings.ExecutionMode, "Oanda", StringComparison.OrdinalIgnoreCase)
        ? sp.GetRequiredService<OandaTradeExecutor>()
        : sp.GetRequiredService<PaperTradeExecutor>();
});

builder.Services.AddSingleton<IRiskManager, FixedFractionalRiskManager>();
builder.Services.AddSingleton<IModelTrainer, ForexModelTrainer>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();
