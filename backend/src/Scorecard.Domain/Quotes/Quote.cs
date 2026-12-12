using Scorecard.Domain.Common;

namespace Scorecard.Domain.Quotes;

public sealed class Quote
{
    private readonly List<QuoteRevision> _revisions = [];

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; }
    public string QuoteNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Guid OwnerUserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public QuoteStatus Status { get; private set; }
    public DateOnly? ValidUntil { get; private set; }
    public LossReason? LossReason { get; private set; }
    public Guid? WonJobId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }

    public IReadOnlyCollection<QuoteRevision> Revisions => _revisions.AsReadOnly();

    private Quote()
    {
    }

    public static string FormatQuoteNumber(int year, int sequence) => $"TKF-{year:D4}-{sequence:D3}";

    public static Result<Quote> Create(
        Guid organizationId,
        string quoteNumber,
        Guid customerId,
        Guid ownerUserId,
        string title,
        decimal initialAmount,
        string? scopeNote,
        DateOnly? validUntil,
        DateTimeOffset createdAtUtc)
    {
        if (organizationId == Guid.Empty || customerId == Guid.Empty || ownerUserId == Guid.Empty)
        {
            return Result<Quote>.Failure(ErrorCode.Validation, "Kurum, müşteri ve sorumlu bilgileri zorunludur.");
        }

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length < 2 || trimmedTitle.Length > 200)
        {
            return Result<Quote>.Failure(ErrorCode.Validation, "Teklif başlığı 2 ile 200 karakter arasında olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(quoteNumber))
        {
            return Result<Quote>.Failure(ErrorCode.Validation, "Teklif numarası zorunludur.");
        }

        var quote = new Quote
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            QuoteNumber = quoteNumber.Trim(),
            CustomerId = customerId,
            OwnerUserId = ownerUserId,
            Title = trimmedTitle,
            Status = QuoteStatus.Draft,
            ValidUntil = validUntil,
            CreatedAtUtc = createdAtUtc
        };

        var r0 = QuoteRevision.Create(organizationId, quote.Id, 0, initialAmount, scopeNote, createdAtUtc);
        if (!r0.IsSuccess)
        {
            return Result<Quote>.Failure(r0.Error!.Code, r0.Error.Message);
        }

        quote._revisions.Add(r0.Value!);
        return Result<Quote>.Success(quote);
    }

    public QuoteRevision LatestRevision =>
        _revisions.OrderByDescending(r => r.RevisionNumber).First();

    public Result<QuoteRevision> AddRevision(decimal amount, string? scopeNote, DateTimeOffset createdAtUtc)
    {
        if (Status.IsClosed())
        {
            return Result<QuoteRevision>.Failure(
                ErrorCode.Conflict,
                "Kapanmış bir teklife yeni revizyon eklenemez.");
        }

        var nextRevisionNumber = _revisions.Count == 0
            ? 0
            : _revisions.Max(r => r.RevisionNumber) + 1;

        var revisionResult = QuoteRevision.Create(
            OrganizationId,
            Id,
            nextRevisionNumber,
            amount,
            scopeNote,
            createdAtUtc);

        if (!revisionResult.IsSuccess)
        {
            return revisionResult;
        }

        _revisions.Add(revisionResult.Value!);
        Status = QuoteStatus.InRevision;
        return revisionResult;
    }

    public Result TransitionStatus(QuoteStatus targetStatus, LossReason? lossReason, DateTimeOffset utcNow)
    {
        if (Status.IsClosed())
        {
            return Result.Failure(
                ErrorCode.Conflict,
                "Kapanmış bir teklifin durumu değiştirilemez.");
        }

        var allowed = (Status, targetStatus) switch
        {
            (QuoteStatus.Draft, QuoteStatus.Sent) => true,
            (QuoteStatus.Draft, QuoteStatus.Abandoned) => true,
            (QuoteStatus.Sent, QuoteStatus.InRevision) => true,
            (QuoteStatus.Sent, QuoteStatus.Won) => true,
            (QuoteStatus.Sent, QuoteStatus.Lost) => true,
            (QuoteStatus.Sent, QuoteStatus.Abandoned) => true,
            (QuoteStatus.InRevision, QuoteStatus.Sent) => true,
            (QuoteStatus.InRevision, QuoteStatus.Won) => true,
            (QuoteStatus.InRevision, QuoteStatus.Lost) => true,
            (QuoteStatus.InRevision, QuoteStatus.Abandoned) => true,
            _ => false
        };

        if (!allowed)
        {
            return Result.Failure(
                ErrorCode.Conflict,
                $"{Status.ToDisplayName()} durumundan {targetStatus.ToDisplayName()} durumuna geçiş yapılamaz.");
        }

        if (targetStatus == QuoteStatus.Lost && lossReason is null)
        {
            return Result.Failure(
                ErrorCode.Validation,
                "KAYBEDİLDİ durumuna geçmek için kayıp nedeni seçilmelidir.");
        }

        Status = targetStatus;
        if (targetStatus == QuoteStatus.Lost)
        {
            LossReason = lossReason;
        }

        if (targetStatus.IsClosed())
        {
            ClosedAtUtc = utcNow;
        }

        return Result.Success();
    }
}
