namespace ForexAIAutomation.Infrastructure.Configuration;

public sealed class OandaOptions
{
    public string Environment { get; init; } = "practice";
    public string? ApiUrl { get; init; }
    public string AccessToken { get; init; } = string.Empty;
    public string AccountId { get; init; } = string.Empty;

    public Uri GetBaseUri()
    {
        if (!string.IsNullOrWhiteSpace(ApiUrl))
        {
            return new Uri(ApiUrl, UriKind.Absolute);
        }

        return string.Equals(Environment, "live", StringComparison.OrdinalIgnoreCase)
            ? new Uri("https://api-fxtrade.oanda.com/", UriKind.Absolute)
            : new Uri("https://api-fxpractice.oanda.com/", UriKind.Absolute);
    }
}
