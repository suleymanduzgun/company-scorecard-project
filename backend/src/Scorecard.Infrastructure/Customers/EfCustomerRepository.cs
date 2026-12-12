using Microsoft.EntityFrameworkCore;
using Scorecard.Application.Customers;
using Scorecard.Domain.Customers;
using Scorecard.Infrastructure.Persistence;

namespace Scorecard.Infrastructure.Customers;

public sealed class EfCustomerRepository(ScorecardDbContext dbContext) : ICustomerRepository
{
    public async Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Customers.OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public Task<Customer?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task AddAsync(Customer customer, CancellationToken cancellationToken) =>
        dbContext.Customers.AddAsync(customer, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
