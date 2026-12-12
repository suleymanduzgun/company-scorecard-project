using Scorecard.Domain.Audit;
using Scorecard.Domain.Quotes;

namespace Scorecard.Application.Quotes;

public interface IQuoteRepository
{
    Task<IReadOnlyList<Quote>> ListWithRevisionsAsync(CancellationToken cancellationToken);
    Task<Quote?> FindByIdWithRevisionsAsync(Guid id, CancellationToken cancellationToken);
    Task<int> GetNextSequenceForYearAsync(int year, CancellationToken cancellationToken);
    Task AddQuoteWithEventAsync(Quote quote, EventLog eventLog, CancellationToken cancellationToken);
    Task<bool> TrySaveNewQuoteWithEventAsync(Quote quote, EventLog eventLog, CancellationToken cancellationToken);
    Task AddRevisionWithEventAsync(QuoteRevision revision, EventLog eventLog, CancellationToken cancellationToken);
    Task AddEventAsync(EventLog eventLog, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventLog>> ListEventsForEntityAsync(Guid entityId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
