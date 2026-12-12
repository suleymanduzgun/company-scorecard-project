namespace Scorecard.Domain.Quotes;

public enum QuoteStatus
{
    Draft = 1,
    Sent = 2,
    InRevision = 3,
    Won = 4,
    Lost = 5,
    Abandoned = 6
}

public static class QuoteStatusExtensions
{
    public static bool IsOpen(this QuoteStatus status) =>
        status is QuoteStatus.Draft or QuoteStatus.Sent or QuoteStatus.InRevision;

    public static bool IsClosed(this QuoteStatus status) => !status.IsOpen();

    public static string ToDisplayName(this QuoteStatus status) => status switch
    {
        QuoteStatus.Draft => "TASLAK",
        QuoteStatus.Sent => "GÖNDERİLDİ",
        QuoteStatus.InRevision => "REVİZYONDA",
        QuoteStatus.Won => "KAZANILDI",
        QuoteStatus.Lost => "KAYBEDİLDİ",
        QuoteStatus.Abandoned => "VAZGEÇİLDİ",
        _ => status.ToString()
    };

    public static bool TryParseStatus(string? value, out QuoteStatus status)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            status = default;
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "draft":
            case "taslak":
                status = QuoteStatus.Draft;
                return true;
            case "sent":
            case "gonderildi":
            case "gönderildi":
                status = QuoteStatus.Sent;
                return true;
            case "inrevision":
            case "in_revision":
            case "revizyonda":
                status = QuoteStatus.InRevision;
                return true;
            case "won":
            case "kazanildi":
            case "kazanıldı":
                status = QuoteStatus.Won;
                return true;
            case "lost":
            case "kaybedildi":
                status = QuoteStatus.Lost;
                return true;
            case "abandoned":
            case "vazgecildi":
            case "vazgeçildi":
                status = QuoteStatus.Abandoned;
                return true;
            default:
                status = default;
                return false;
        }
    }
}
