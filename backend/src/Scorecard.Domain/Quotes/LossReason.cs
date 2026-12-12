namespace Scorecard.Domain.Quotes;

public enum LossReason
{
    Price = 1,
    Competitor = 2,
    Timing = 3,
    Other = 4
}

public static class LossReasonExtensions
{
    public static string ToDisplayName(this LossReason reason) => reason switch
    {
        LossReason.Price => "Fiyat",
        LossReason.Competitor => "Rakip",
        LossReason.Timing => "Zamanlama",
        LossReason.Other => "Diğer",
        _ => reason.ToString()
    };

    public static bool TryParseLossReason(string? value, out LossReason reason)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            reason = default;
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "price":
            case "fiyat":
                reason = LossReason.Price;
                return true;
            case "competitor":
            case "rakip":
                reason = LossReason.Competitor;
                return true;
            case "timing":
            case "zamanlama":
                reason = LossReason.Timing;
                return true;
            case "other":
            case "diger":
            case "diğer":
                reason = LossReason.Other;
                return true;
            default:
                reason = default;
                return false;
        }
    }
}
