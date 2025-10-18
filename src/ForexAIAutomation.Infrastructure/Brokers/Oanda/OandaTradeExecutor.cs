using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ForexAIAutomation.Core.Enums;
using ForexAIAutomation.Core.Interfaces;
using ForexAIAutomation.Core.Models;
using ForexAIAutomation.Core.Results;
using ForexAIAutomation.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ForexAIAutomation.Infrastructure.Brokers.Oanda;

public sealed class OandaTradeExecutor : ITradeExecutor
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly OandaOptions _options;
    private readonly ILogger<OandaTradeExecutor> _logger;

    public OandaTradeExecutor(
        IHttpClientFactory httpClientFactory,
        IOptions<OandaOptions> options,
        ILogger<OandaTradeExecutor> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<TradeExecutionResult> ExecuteAsync(TradeOrder order, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.AccountId))
        {
            return new TradeExecutionResult(order.Id, false, null, "OANDA AccountId is not configured.");
        }

        var client = _httpClientFactory.CreateClient(OandaMarketDataProvider.HttpClientName);
        var instrument = $"{order.Symbol.BaseCurrency}_{order.Symbol.QuoteCurrency}";
        var units = order.Direction == TradeDirection.Long
            ? Math.Abs(order.Units)
            : -Math.Abs(order.Units);

        var payload = new OandaOrderRequest(new OandaOrderPayload(
            Type: "MARKET",
            Instrument: instrument,
            Units: units.ToString(CultureInfo.InvariantCulture),
            TimeInForce: "FOK",
            PositionFill: "DEFAULT",
            StopLossOnFill: order.StopLoss.HasValue
                ? new PriceOnFill(order.StopLoss.Value.ToString(CultureInfo.InvariantCulture))
                : null,
            TakeProfitOnFill: order.TakeProfit.HasValue
                ? new PriceOnFill(order.TakeProfit.Value.ToString(CultureInfo.InvariantCulture))
                : null));

        var endpoint = $"v3/accounts/{_options.AccountId}/orders";
        using var response = await client.PostAsJsonAsync(endpoint, payload, cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            var success = await response.Content.ReadFromJsonAsync<OandaOrderSuccess>(cancellationToken: cancellationToken);
            var providerOrderId = success?.OrderFillTransaction?.Id ?? success?.OrderCreateTransaction?.Id;
            return new TradeExecutionResult(
                order.Id,
                true,
                providerOrderId,
                null);
        }

        var error = await response.Content.ReadFromJsonAsync<OandaOrderError>(cancellationToken: cancellationToken);
        var reason = error?.ErrorMessage ?? response.ReasonPhrase ?? "Unknown error";
        _logger.LogError("OANDA order failed for {Symbol}: {Reason}", order.Symbol, reason);

        return new TradeExecutionResult(order.Id, false, null, reason);
    }

    private sealed record OandaOrderRequest(
        [property: JsonPropertyName("order")] OandaOrderPayload Order);

    private sealed record OandaOrderPayload(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("instrument")] string Instrument,
        [property: JsonPropertyName("units")] string Units,
        [property: JsonPropertyName("timeInForce")] string TimeInForce,
        [property: JsonPropertyName("positionFill")] string PositionFill,
        [property: JsonPropertyName("stopLossOnFill")] PriceOnFill? StopLossOnFill,
        [property: JsonPropertyName("takeProfitOnFill")] PriceOnFill? TakeProfitOnFill);

    private sealed record PriceOnFill(
        [property: JsonPropertyName("price")] string Price);

    private sealed record OandaOrderSuccess(
        [property: JsonPropertyName("orderCreateTransaction")] OandaTransaction? OrderCreateTransaction,
        [property: JsonPropertyName("orderFillTransaction")] OandaTransaction? OrderFillTransaction);

    private sealed record OandaTransaction(
        [property: JsonPropertyName("id")] string Id);

    private sealed record OandaOrderError(
        [property: JsonPropertyName("errorMessage")] string? ErrorMessage,
        [property: JsonPropertyName("errorCode")] string? ErrorCode);
}
