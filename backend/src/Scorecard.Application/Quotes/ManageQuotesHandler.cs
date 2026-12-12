using Scorecard.Application.Customers;
using Scorecard.Application.Identity;
using Scorecard.Application.Tenancy;
using Scorecard.Domain.Audit;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Quotes;

namespace Scorecard.Application.Quotes;

public sealed class ManageQuotesHandler(
    IQuoteRepository quoteRepository,
    ICustomerRepository customerRepository,
    IAuthRepository authRepository,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
{
    public async Task<Result<QuotesPipelineDto>> GetPipelineAsync(
        string? statusFilter,
        Guid? ownerUserIdFilter,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null)
        {
            return Result<QuotesPipelineDto>.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        var allQuotes = await quoteRepository.ListWithRevisionsAsync(cancellationToken);
        var customers = (await customerRepository.ListAsync(cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);
        var users = (await authRepository.ListCurrentOrganizationUsersAsync(cancellationToken))
            .ToDictionary(u => u.Id, u => u.FullName);

        var now = timeProvider.GetUtcNow();
        var summary = ComputeSummary(allQuotes);

        IEnumerable<Quote> filtered = allQuotes;
        if (!string.IsNullOrWhiteSpace(statusFilter) &&
            !string.Equals(statusFilter.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(statusFilter.Trim(), "open", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(q => q.Status.IsOpen());
            }
            else if (QuoteStatusExtensions.TryParseStatus(statusFilter, out var parsed))
            {
                filtered = filtered.Where(q => q.Status == parsed);
            }
        }

        if (ownerUserIdFilter.HasValue && ownerUserIdFilter.Value != Guid.Empty)
        {
            filtered = filtered.Where(q => q.OwnerUserId == ownerUserIdFilter.Value);
        }

        var dtos = filtered
            .OrderByDescending(q => q.CreatedAtUtc)
            .Select(q => MapQuote(q, customers, users, now))
            .ToArray();

        return Result<QuotesPipelineDto>.Success(new QuotesPipelineDto(summary, dtos));
    }

    public async Task<Result<QuoteDto>> GetByIdAsync(Guid quoteId, CancellationToken cancellationToken)
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null)
        {
            return Result<QuoteDto>.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        var quote = await quoteRepository.FindByIdWithRevisionsAsync(quoteId, cancellationToken);
        if (quote is null)
        {
            return Result<QuoteDto>.Failure(ErrorCode.NotFound, "Teklif bulunamadı.");
        }

        var customers = (await customerRepository.ListAsync(cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);
        var users = (await authRepository.ListCurrentOrganizationUsersAsync(cancellationToken))
            .ToDictionary(u => u.Id, u => u.FullName);

        return Result<QuoteDto>.Success(MapQuote(quote, customers, users, timeProvider.GetUtcNow()));
    }

    public async Task<Result<QuoteDto>> CreateAsync(
        CreateQuoteCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureCanManageSales();
        if (!authz.IsSuccess)
        {
            return Result<QuoteDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        var customer = await customerRepository.FindByIdAsync(command.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result<QuoteDto>.Failure(ErrorCode.NotFound, "Müşteri bulunamadı.");
        }

        var ownerUserId = command.OwnerUserId.HasValue && command.OwnerUserId.Value != Guid.Empty
            ? command.OwnerUserId.Value
            : tenantContext.UserId!.Value;

        var ownerUser = await authRepository.FindCurrentOrganizationUserByIdAsync(ownerUserId, cancellationToken);
        if (ownerUser is null)
        {
            return Result<QuoteDto>.Failure(ErrorCode.NotFound, "Sorumlu kullanıcı bulunamadı.");
        }

        const int maxAttempts = 3;
        var now = timeProvider.GetUtcNow();

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var nextSequence = await quoteRepository.GetNextSequenceForYearAsync(now.Year, cancellationToken);
            var quoteNumber = Quote.FormatQuoteNumber(now.Year, nextSequence);

            var created = Quote.Create(
                tenantContext.OrganizationId!.Value,
                quoteNumber,
                customer.Id,
                ownerUser.Id,
                command.Title,
                command.Amount,
                command.ScopeNote,
                command.ValidUntil,
                now);

            if (!created.IsSuccess)
            {
                return Result<QuoteDto>.Failure(created.Error!.Code, created.Error.Message);
            }

            var quote = created.Value!;
            var eventLog = EventLog.Create(
                tenantContext.OrganizationId.Value,
                "Quote",
                quote.Id,
                "QuoteCreated",
                $"{quote.QuoteNumber} oluşturuldu (R0: {quote.LatestRevision.Amount:0.##})",
                tenantContext.UserId!.Value,
                now);

            if (await quoteRepository.TrySaveNewQuoteWithEventAsync(quote, eventLog, cancellationToken))
            {
                var customers = new Dictionary<Guid, string> { [customer.Id] = customer.Name };
                var users = new Dictionary<Guid, string> { [ownerUser.Id] = ownerUser.FullName };
                return Result<QuoteDto>.Success(MapQuote(quote, customers, users, now));
            }
        }

        return Result<QuoteDto>.Failure(
            ErrorCode.Conflict,
            "Eşzamanlı teklif numarası çakışması oluştu. Lütfen tekrar deneyin.");
    }

    public async Task<Result<QuoteDto>> AddRevisionAsync(
        AddQuoteRevisionCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureCanManageSales();
        if (!authz.IsSuccess)
        {
            return Result<QuoteDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        var quote = await quoteRepository.FindByIdWithRevisionsAsync(command.QuoteId, cancellationToken);
        if (quote is null)
        {
            return Result<QuoteDto>.Failure(ErrorCode.NotFound, "Teklif bulunamadı.");
        }

        var now = timeProvider.GetUtcNow();
        var revResult = quote.AddRevision(command.Amount, command.ScopeNote, now);
        if (!revResult.IsSuccess)
        {
            return Result<QuoteDto>.Failure(revResult.Error!.Code, revResult.Error.Message);
        }

        var rev = revResult.Value!;
        var eventLog = EventLog.Create(
            tenantContext.OrganizationId!.Value,
            "Quote",
            quote.Id,
            "QuoteRevisionAdded",
            $"{quote.QuoteNumber} R{rev.RevisionNumber} eklendi ({rev.Amount:0.##})",
            tenantContext.UserId!.Value,
            now);

        await quoteRepository.AddRevisionWithEventAsync(rev, eventLog, cancellationToken);
        await quoteRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(quote.Id, cancellationToken);
    }

    public async Task<Result<QuoteDto>> TransitionStatusAsync(
        TransitionQuoteStatusCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureCanManageSales();
        if (!authz.IsSuccess)
        {
            return Result<QuoteDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        if (!QuoteStatusExtensions.TryParseStatus(command.TargetStatus, out var targetStatus))
        {
            return Result<QuoteDto>.Failure(ErrorCode.Validation, "Geçersiz teklif durumu.");
        }

        LossReason? parsedLossReason = null;
        if (!string.IsNullOrWhiteSpace(command.LossReason))
        {
            if (!LossReasonExtensions.TryParseLossReason(command.LossReason, out var parsedReason))
            {
                return Result<QuoteDto>.Failure(ErrorCode.Validation, "Geçersiz kayıp nedeni.");
            }
            parsedLossReason = parsedReason;
        }

        var quote = await quoteRepository.FindByIdWithRevisionsAsync(command.QuoteId, cancellationToken);
        if (quote is null)
        {
            return Result<QuoteDto>.Failure(ErrorCode.NotFound, "Teklif bulunamadı.");
        }

        var previousStatus = quote.Status;
        var now = timeProvider.GetUtcNow();
        var transition = quote.TransitionStatus(targetStatus, parsedLossReason, now);
        if (!transition.IsSuccess)
        {
            return Result<QuoteDto>.Failure(transition.Error!.Code, transition.Error.Message);
        }

        var reasonSuffix = parsedLossReason.HasValue ? $" (Neden: {parsedLossReason.Value.ToDisplayName()})" : string.Empty;
        var eventLog = EventLog.Create(
            tenantContext.OrganizationId!.Value,
            "Quote",
            quote.Id,
            "QuoteStatusChanged",
            $"{quote.QuoteNumber}: {previousStatus.ToDisplayName()} → {targetStatus.ToDisplayName()}{reasonSuffix}",
            tenantContext.UserId!.Value,
            now);

        await quoteRepository.AddEventAsync(eventLog, cancellationToken);
        await quoteRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(quote.Id, cancellationToken);
    }

    public static PipelineSummaryDto ComputeSummary(IReadOnlyCollection<Quote> quotes)
    {
        var openQuotes = quotes.Where(q => q.Status.IsOpen()).ToArray();
        var wonQuotes = quotes.Where(q => q.Status == QuoteStatus.Won).ToArray();
        var lostQuotes = quotes.Where(q => q.Status == QuoteStatus.Lost).ToArray();

        var openTotal = openQuotes.Sum(q => q.LatestRevision.Amount);
        var wonTotal = wonQuotes.Sum(q => q.LatestRevision.Amount);
        var lostTotal = lostQuotes.Sum(q => q.LatestRevision.Amount);

        var decidedCount = wonQuotes.Length + lostQuotes.Length;
        decimal? winRateCount = decidedCount == 0
            ? null
            : decimal.Round((decimal)wonQuotes.Length * 100m / decidedCount, 1, MidpointRounding.AwayFromZero);

        var decidedAmount = wonTotal + lostTotal;
        decimal? winRateAmount = decidedAmount == 0m
            ? null
            : decimal.Round(wonTotal * 100m / decidedAmount, 1, MidpointRounding.AwayFromZero);

        return new PipelineSummaryDto(
            openTotal,
            openQuotes.Length,
            wonQuotes.Length,
            wonTotal,
            lostQuotes.Length,
            lostTotal,
            winRateCount,
            winRateAmount);
    }

    private Result EnsureCanManageSales()
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null || tenantContext.UserId is null || tenantContext.Role is null)
        {
            return Result.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        if (tenantContext.Role.Value is not (UserRole.Owner or UserRole.Sales))
        {
            return Result.Failure(
                ErrorCode.Forbidden,
                "Bu işlem yalnızca Sahip veya Satış yetkisine açıktır.");
        }

        return Result.Success();
    }

    private static QuoteDto MapQuote(
        Quote q,
        IReadOnlyDictionary<Guid, string> customers,
        IReadOnlyDictionary<Guid, string> users,
        DateTimeOffset utcNow)
    {
        var latest = q.LatestRevision;
        int? ageDays = q.Status.IsOpen()
            ? Math.Max(0, (int)(utcNow.UtcDateTime.Date - q.CreatedAtUtc.UtcDateTime.Date).TotalDays)
            : null;

        var revisions = q.Revisions
            .OrderBy(r => r.RevisionNumber)
            .Select(r => new QuoteRevisionDto(
                r.Id,
                r.RevisionNumber,
                $"R{r.RevisionNumber}",
                r.Amount,
                r.ScopeNote,
                r.CreatedAtUtc))
            .ToArray();

        return new QuoteDto(
            q.Id,
            q.QuoteNumber,
            q.CustomerId,
            customers.GetValueOrDefault(q.CustomerId, "—"),
            q.OwnerUserId,
            users.GetValueOrDefault(q.OwnerUserId, "—"),
            q.Title,
            q.Status,
            q.Status.ToDisplayName(),
            latest.Amount,
            latest.RevisionNumber,
            $"R{latest.RevisionNumber}",
            ageDays,
            q.ValidUntil,
            q.LossReason,
            q.LossReason?.ToDisplayName(),
            q.CreatedAtUtc,
            q.ClosedAtUtc,
            revisions);
    }
}
