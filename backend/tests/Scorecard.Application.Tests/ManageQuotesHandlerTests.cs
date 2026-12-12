using Scorecard.Application.Customers;
using Scorecard.Application.Identity;
using Scorecard.Application.Quotes;
using Scorecard.Application.Tenancy;
using Scorecard.Domain.Audit;
using Scorecard.Domain.Common;
using Scorecard.Domain.Customers;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Quotes;
using Xunit;

namespace Scorecard.Application.Tests;

public sealed class ManageQuotesHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateQuote_AssignsSequentialNumberR0AndEventLog_RejectsNonPositiveAmount()
    {
        var (handler, customer, quoteRepo, _) = CreateFixture(FixedNow);

        var badAmount = await handler.CreateAsync(
            new CreateQuoteCommand(customer.Id, "Geçersiz", 0m, null, null, null),
            CancellationToken.None);
        Assert.False(badAmount.IsSuccess);
        Assert.Equal(ErrorCode.Validation, badAmount.Error!.Code);

        var first = await handler.CreateAsync(
            new CreateQuoteCommand(customer.Id, "Depo Otomasyon", 450000m, "İlk teklif", null, null),
            CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal("TKF-2026-001", first.Value!.QuoteNumber);
        Assert.Equal(QuoteStatus.Draft, first.Value.Status);
        Assert.Equal("R0", first.Value.CurrentRevisionLabel);
        Assert.Single(quoteRepo.Events);

        var second = await handler.CreateAsync(
            new CreateQuoteCommand(customer.Id, "Bakım", 120000m, null, null, null),
            CancellationToken.None);
        Assert.True(second.IsSuccess);
        Assert.Equal("TKF-2026-002", second.Value!.QuoteNumber);
        Assert.Equal(2, quoteRepo.Events.Count);
    }

    [Fact]
    public async Task PipelineSummary_CalculatesOpenTotalAgeAndWinRateWithZeroDenominatorSafe()
    {
        var clock = new AuthHandlersTests.MutableTimeProvider(FixedNow);
        var (handler, customer, _, _) = CreateFixture(clock);

        var emptyPipeline = await handler.GetPipelineAsync("all", null, CancellationToken.None);
        Assert.True(emptyPipeline.IsSuccess);
        Assert.Equal(0m, emptyPipeline.Value!.Summary.OpenTotalAmount);
        Assert.Null(emptyPipeline.Value.Summary.WinRateByCountPercent);
        Assert.Null(emptyPipeline.Value.Summary.WinRateByAmountPercent);

        var q1 = (await handler.CreateAsync(new CreateQuoteCommand(customer.Id, "Açık İş", 500000m, null, null, null), CancellationToken.None)).Value!;
        await handler.AddRevisionAsync(new AddQuoteRevisionCommand(q1.Id, 400000m, "İndirim"), CancellationToken.None);

        var q2 = (await handler.CreateAsync(new CreateQuoteCommand(customer.Id, "Kazanılan İş", 300000m, null, null, null), CancellationToken.None)).Value!;
        await handler.TransitionStatusAsync(new TransitionQuoteStatusCommand(q2.Id, "Sent", null), CancellationToken.None);
        await handler.TransitionStatusAsync(new TransitionQuoteStatusCommand(q2.Id, "Won", null), CancellationToken.None);

        var q3 = (await handler.CreateAsync(new CreateQuoteCommand(customer.Id, "Kaybedilen İş", 100000m, null, null, null), CancellationToken.None)).Value!;
        await handler.TransitionStatusAsync(new TransitionQuoteStatusCommand(q3.Id, "Sent", null), CancellationToken.None);
        await handler.TransitionStatusAsync(new TransitionQuoteStatusCommand(q3.Id, "Lost", "Price"), CancellationToken.None);

        var q4 = (await handler.CreateAsync(new CreateQuoteCommand(customer.Id, "Vazgeçilen", 999999m, null, null, null), CancellationToken.None)).Value!;
        await handler.TransitionStatusAsync(new TransitionQuoteStatusCommand(q4.Id, "Abandoned", null), CancellationToken.None);

        clock.Advance(TimeSpan.FromDays(10));

        var pipeline = await handler.GetPipelineAsync("all", null, CancellationToken.None);
        Assert.True(pipeline.IsSuccess);
        var summary = pipeline.Value!.Summary;

        // Open total uses latest revision (400000, not 500000)
        Assert.Equal(400000m, summary.OpenTotalAmount);
        Assert.Equal(1, summary.OpenCount);
        // Win rate excludes Abandoned: 1 won / (1 won + 1 lost) = 50%, amount 300k / 400k = 75%
        Assert.Equal(50.0m, summary.WinRateByCountPercent);
        Assert.Equal(75.0m, summary.WinRateByAmountPercent);

        var openItem = pipeline.Value.Quotes.Single(q => q.Id == q1.Id);
        Assert.Equal(10, openItem.AgeDays);
    }

    private static (ManageQuotesHandler Handler, Customer Customer, InMemoryQuoteRepository QuoteRepo, InMemoryCustomerRepository CustomerRepo)
        CreateFixture(DateTimeOffset now) => CreateFixture(new AuthHandlersTests.FixedTimeProvider(now));

    private static (ManageQuotesHandler Handler, Customer Customer, InMemoryQuoteRepository QuoteRepo, InMemoryCustomerRepository CustomerRepo)
        CreateFixture(TimeProvider clock)
    {
        var authRepo = new AuthHandlersTests.InMemoryAuthRepository();
        var hasher = new AuthHandlersTests.PlainTestPasswordHasher();
        var reg = new RegisterOrganizationHandler(authRepo, hasher, clock)
            .HandleAsync(new RegisterOrganizationCommand("Boreas", "TRY", 1, "Aslı Demir", "asli@boreas.com", "Parola123"), CancellationToken.None)
            .GetAwaiter().GetResult().Value!;

        authRepo.ActiveOrgId = reg.OrganizationId;
        var tenant = new FakeTenantContext(true, reg.OrganizationId, reg.UserId, UserRole.Sales);
        var customerRepo = new InMemoryCustomerRepository();
        var customer = Customer.Create(reg.OrganizationId, "Vega Lojistik", "info@vega.com", ["VIP"], clock.GetUtcNow()).Value!;
        customerRepo.Customers.Add(customer);

        var quoteRepo = new InMemoryQuoteRepository();
        var handler = new ManageQuotesHandler(quoteRepo, customerRepo, authRepo, tenant, clock);
        return (handler, customer, quoteRepo, customerRepo);
    }

    private sealed record FakeTenantContext(bool IsAuthenticated, Guid? OrganizationId, Guid? UserId, UserRole? Role) : ITenantContext;

    private sealed class InMemoryCustomerRepository : ICustomerRepository
    {
        public List<Customer> Customers { get; } = [];
        public Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Customer>>(Customers.ToArray());
        public Task<Customer?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Customers.FirstOrDefault(c => c.Id == id));
        public Task AddAsync(Customer customer, CancellationToken cancellationToken) { Customers.Add(customer); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryQuoteRepository : IQuoteRepository
    {
        public List<Quote> Quotes { get; } = [];
        public List<EventLog> Events { get; } = [];

        public Task<IReadOnlyList<Quote>> ListWithRevisionsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Quote>>(Quotes.ToArray());
        public Task<Quote?> FindByIdWithRevisionsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Quotes.FirstOrDefault(q => q.Id == id));
        public Task<int> GetNextSequenceForYearAsync(int year, CancellationToken cancellationToken)
        {
            var prefix = $"TKF-{year:D4}-";
            var max = Quotes
                .Where(q => q.QuoteNumber.StartsWith(prefix, StringComparison.Ordinal))
                .Select(q => int.TryParse(q.QuoteNumber[prefix.Length..], out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();
            return Task.FromResult(max + 1);
        }

        public Task AddQuoteWithEventAsync(Quote quote, EventLog eventLog, CancellationToken cancellationToken)
        {
            Quotes.Add(quote);
            Events.Add(eventLog);
            return Task.CompletedTask;
        }

        public Task<bool> TrySaveNewQuoteWithEventAsync(Quote quote, EventLog eventLog, CancellationToken cancellationToken)
        {
            if (Quotes.Any(q => q.QuoteNumber == quote.QuoteNumber))
            {
                return Task.FromResult(false);
            }
            Quotes.Add(quote);
            Events.Add(eventLog);
            return Task.FromResult(true);
        }

        public Task AddRevisionWithEventAsync(QuoteRevision revision, EventLog eventLog, CancellationToken cancellationToken)
        {
            Events.Add(eventLog);
            return Task.CompletedTask;
        }

        public Task AddEventAsync(EventLog eventLog, CancellationToken cancellationToken)
        {
            Events.Add(eventLog);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<EventLog>> ListEventsForEntityAsync(Guid entityId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<EventLog>>(Events.Where(e => e.EntityId == entityId).ToArray());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
