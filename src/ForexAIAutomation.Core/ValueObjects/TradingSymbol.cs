namespace ForexAIAutomation.Core.ValueObjects;

/// <summary>
/// Normalised representation of a forex trading pair (e.g. EURUSD).
/// </summary>
public readonly record struct TradingSymbol(string BaseCurrency, string QuoteCurrency)
{
    public string Code => $"{BaseCurrency}{QuoteCurrency}".ToUpperInvariant();

    public override string ToString() => Code;

    public static TradingSymbol Parse(string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol) || symbol.Length < 6)
        {
            throw new ArgumentException("Symbol must contain at least 6 characters.", nameof(symbol));
        }

        symbol = symbol.Trim().ToUpperInvariant();
        return new TradingSymbol(symbol[..3], symbol.Substring(3, 3));
    }
}
