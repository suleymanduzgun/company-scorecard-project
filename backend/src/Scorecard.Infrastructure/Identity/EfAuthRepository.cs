using Microsoft.EntityFrameworkCore;
using Scorecard.Application.Identity;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Tenancy;
using Scorecard.Infrastructure.Persistence;

namespace Scorecard.Infrastructure.Identity;

public sealed class EfAuthRepository(ScorecardDbContext dbContext) : IAuthRepository
{
    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        // System auth flow: global email uniqueness check across tenants before registration/user creation.
        return dbContext.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public async Task<(User User, Organization Organization)?> FindUserByEmailForAuthAsync(
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        // System auth flow: authenticate user by email before tenant session exists.
        var user = await dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return null;
        }

        // System auth flow: resolve owning organization for authenticated principal claims.
        var organization = await dbContext.Organizations
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Id == user.OrganizationId, cancellationToken);

        return organization is null ? null : (user, organization);
    }

    public async Task<(User User, Organization Organization)?> GetCurrentUserAndOrganizationAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var organization = await dbContext.Organizations.FirstOrDefaultAsync(cancellationToken);
        return organization is null ? null : (user, organization);
    }

    public Task<Organization?> GetCurrentOrganizationAsync(CancellationToken cancellationToken) =>
        dbContext.Organizations.FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<User>> ListCurrentOrganizationUsersAsync(CancellationToken cancellationToken) =>
        await dbContext.Users.OrderBy(u => u.CreatedAtUtc).ToListAsync(cancellationToken);

    public Task<User?> FindCurrentOrganizationUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<int> CountOwnersInCurrentOrganizationAsync(CancellationToken cancellationToken) =>
        dbContext.Users.CountAsync(u => u.Role == UserRole.Owner, cancellationToken);

    public async Task AddOrganizationWithOwnerAsync(
        Organization organization,
        User owner,
        CancellationToken cancellationToken)
    {
        await dbContext.Organizations.AddAsync(organization, cancellationToken);
        await dbContext.Users.AddAsync(owner, cancellationToken);
    }

    public Task AddUserAsync(User user, CancellationToken cancellationToken) =>
        dbContext.Users.AddAsync(user, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
