using Scorecard.Domain.Common;

namespace Scorecard.Domain.Customers;

public sealed class Customer
{
    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? ContactInfo { get; private set; }
    public string[] Tags { get; private set; } = [];
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Customer()
    {
    }

    public static Result<Customer> Create(
        Guid organizationId,
        string name,
        string? contactInfo,
        IEnumerable<string>? tags,
        DateTimeOffset createdAtUtc)
    {
        if (organizationId == Guid.Empty)
        {
            return Result<Customer>.Failure(ErrorCode.Validation, "Kurum kimliği zorunludur.");
        }

        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2 || trimmedName.Length > 150)
        {
            return Result<Customer>.Failure(
                ErrorCode.Validation,
                "Müşteri unvanı 2 ile 150 karakter arasında olmalıdır.");
        }

        return Result<Customer>.Success(new Customer
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            Name = trimmedName,
            ContactInfo = NormalizeOptional(contactInfo, 300),
            Tags = NormalizeTags(tags),
            CreatedAtUtc = createdAtUtc
        });
    }

    public Result Update(string name, string? contactInfo, IEnumerable<string>? tags)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2 || trimmedName.Length > 150)
        {
            return Result.Failure(
                ErrorCode.Validation,
                "Müşteri unvanı 2 ile 150 karakter arasında olmalıdır.");
        }

        Name = trimmedName;
        ContactInfo = NormalizeOptional(contactInfo, 300);
        Tags = NormalizeTags(tags);
        return Result.Success();
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    private static string[] NormalizeTags(IEnumerable<string>? tags) =>
        tags is null
            ? []
            : tags
                .Select(t => t?.Trim() ?? string.Empty)
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToArray();
}
