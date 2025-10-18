using ForexAIAutomation.Core.Models;
using ForexAIAutomation.ML.Models;

namespace ForexAIAutomation.ML.FeatureEngineering;

public sealed class FeatureEngineeringService
{
    public IReadOnlyList<FeatureRow> BuildFeatureRows(IReadOnlyList<PriceBar> bars)
    {
        if (bars.Count < 2)
        {
            return Array.Empty<FeatureRow>();
        }

        var ordered = bars.OrderBy(bar => bar.CloseTime).ToArray();
        var rows = new List<FeatureRow>(ordered.Length - 1);

        for (var i = 1; i < ordered.Length; i++)
        {
            var prev = ordered[i - 1];
            var current = ordered[i];

            var priceChange = SafeRatio(current.Close - prev.Close, prev.Close);
            var volumeChange = SafeRatio((decimal)current.Volume - (decimal)prev.Volume, (decimal)prev.Volume);

            rows.Add(new FeatureRow
            {
                Symbol = current.Symbol.Code,
                PriceChange = (float)priceChange,
                HighLowRange = (float)SafeRatio(current.High - current.Low, current.Low),
                Body = (float)SafeRatio(current.Close - current.Open, current.Open),
                VolumeChange = (float)volumeChange,
                Label = (float)priceChange
            });
        }

        return rows;
    }

    private static decimal SafeRatio(decimal numerator, decimal denominator) =>
        denominator == 0 ? 0 : numerator / denominator;
}
