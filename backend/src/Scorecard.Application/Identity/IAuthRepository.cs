using Scorecard.Domain.Identity;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Application.Identity;

public interface IAuthRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<(User User, Organization Organization)?> FindUserByEmailForAuthAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<(User User, Organization Organization)?> GetCurrentUserAndOrganizationAsync(Guid userId, CancellationToken cancellationToken);
    Task<Organization?> GetCurrentOrganizationAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<User>> ListCurrentOrganizationUsersAsync(CancellationToken cancellationToken);
    Task<User?> FindCurrentOrganizationUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<int> CountOwnersInCurrentOrganizationAsync(CancellationToken cancellationToken);
    Task AddOrganizationWithOwnerAsync(Organization organization, User owner, CancellationToken cancellationToken);
    Task AddUserAsync(User user, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
