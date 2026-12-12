using Scorecard.Domain.Common;

namespace Scorecard.Domain.Tenancy;

public sealed class Organization
{
    public const string DefaultCurrency = "TRY";
    public const int DefaultFiscalYearStartMonth = 1;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Currency { get; private set; } = DefaultCurrency;
    public int FiscalYearStartMonth { get; private set; } = DefaultFiscalYearStartMonth;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Organization()
    {
    }

    public static Result<Organization> Create(
        string name,
        string? currency,
        int? fiscalYearStartMonth,
        DateTimeOffset createdAtUtc)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2 || trimmedName.Length > 150)
        {
            return Result<Organization>.Failure(
                ErrorCode.Validation,
                "Kurum adı 2 ile 150 karakter arasında olmalıdır.");
        }

        var normalizedCurrency = string.IsNullOrWhiteSpace(currency)
            ? DefaultCurrency
            : currency.Trim().ToUpperInvariant();

        if (normalizedCurrency.Length != 3 || !normalizedCurrency.All(char.IsAsciiLetterUpper))
        {
            return Result<Organization>.Failure(
                ErrorCode.Validation,
                "Para birimi 3 harfli ISO kodu olmalıdır (ör. TRY, USD, EUR).");
        }

        var startMonth = fiscalYearStartMonth ?? DefaultFiscalYearStartMonth;
        if (startMonth < 1 || startMonth > 12)
        {
            return Result<Organization>.Failure(
                ErrorCode.Validation,
                "Mali yıl başlangıç ayı 1 ile 12 arasında olmalıdır.");
        }

        return Result<Organization>.Success(new Organization
        {
            Id = Guid.CreateVersion7(),
            Name = trimmedName,
            Currency = normalizedCurrency,
            FiscalYearStartMonth = startMonth,
            CreatedAtUtc = createdAtUtc
        });
    }
}
