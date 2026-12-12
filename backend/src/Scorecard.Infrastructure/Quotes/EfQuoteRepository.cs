using Microsoft.EntityFrameworkCore;
using Scorecard.Application.Quotes;
using Scorecard.Domain.Audit;
using Scorecard.Domain.Quotes;
using Scorecard.Infrastructure.Persistence;

namespace Scorecard.Infrastructure.Quotes;

public sealed class EfQuoteRepository(ScorecardDbContext dbContext) : IQuoteRepository
{
    public async Task<IReadOnlyList<Quote>> ListWithRevisionsAsync(CancellationToken cancellationToken) =>
        await dbContext.Quotes
            .Include(q => q.Revisions)
            .OrderByDescending(q => q.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<Quote?> FindByIdWithRevisionsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Quotes
            .Include(q => q.Revisions)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

    public async Task<int> GetNextSequenceForYearAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"TKF-{year:D4}-";
        var numbers = await dbContext.Quotes
            .Where(q => q.QuoteNumber.StartsWith(prefix))
            .Select(q => q.QuoteNumber)
            .ToListAsync(cancellationToken);

        var max = numbers
            .Select(n => int.TryParse(n[prefix.Length..], out var parsed) ? parsed : 0)
            .DefaultIfEmpty(0)
            .Max();

        return max + 1;
    }

    public async Task AddQuoteWithEventAsync(Quote quote, EventLog eventLog, CancellationToken cancellationToken)
    {
        await dbContext.Quotes.AddAsync(quote, cancellationToken);
        await dbContext.EventLogs.AddAsync(eventLog, cancellationToken);
    }

    public async Task AddRevisionWithEventAsync(QuoteRevision revision, EventLog eventLog, CancellationToken cancellationToken)
    {
        await dbContext.QuoteRevisions.AddAsync(revision, cancellationToken);
        await dbContext.EventLogs.AddAsync(eventLog, cancellationToken);
    }

    public Task AddEventAsync(EventLog eventLog, CancellationToken cancellationToken) =>
        dbContext.EventLogs.AddAsync(eventLog, cancellationToken).AsTask();

    public async Task<IReadOnlyList<EventLog>> ListEventsForEntityAsync(Guid entityId, CancellationToken cancellationToken) =>
        await dbContext.EventLogs
            .Where(e => e.EntityId == entityId)
            .OrderBy(e => e.OccurredAtUtc)
            .ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
