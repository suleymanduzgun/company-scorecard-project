using Scorecard.Domain.Common;

namespace Scorecard.Domain.Quotes;

public sealed class QuoteRevision
{
    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; }
    public Guid QuoteId { get; private set; }
    public int RevisionNumber { get; private set; }
    public decimal Amount { get; private set; }
    public string? ScopeNote { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private QuoteRevision()
    {
    }

    public static Result<QuoteRevision> Create(
        Guid organizationId,
        Guid quoteId,
        int revisionNumber,
        decimal amount,
        string? scopeNote,
        DateTimeOffset createdAtUtc)
    {
        if (organizationId == Guid.Empty || quoteId == Guid.Empty)
        {
            return Result<QuoteRevision>.Failure(ErrorCode.Validation, "Teklif ve kurum kimliği zorunludur.");
        }

        if (revisionNumber < 0)
        {
            return Result<QuoteRevision>.Failure(ErrorCode.Validation, "Revizyon numarası negatif olamaz.");
        }

        if (amount <= 0m)
        {
            return Result<QuoteRevision>.Failure(ErrorCode.Validation, "Teklif tutarı sıfırdan büyük olmalıdır.");
        }

        return Result<QuoteRevision>.Success(new QuoteRevision
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            QuoteId = quoteId,
            RevisionNumber = revisionNumber,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            ScopeNote = string.IsNullOrWhiteSpace(scopeNote) ? null : scopeNote.Trim(),
            CreatedAtUtc = createdAtUtc
        });
    }
}
