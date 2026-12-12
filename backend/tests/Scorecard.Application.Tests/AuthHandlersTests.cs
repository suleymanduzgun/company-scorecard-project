using Scorecard.Application.Identity;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Tenancy;
using Xunit;

namespace Scorecard.Application.Tests;

public sealed class AuthHandlersTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Register_ValidInput_CreatesOrgWithDefaultsAndOwner()
    {
        var repo = new InMemoryAuthRepository();
        var handler = new RegisterOrganizationHandler(repo, new PlainTestPasswordHasher(), new FixedTimeProvider(FixedNow));

        var result = await handler.HandleAsync(
            new RegisterOrganizationCommand("Boreas Mühendislik", null, null, "Selim Boreas", "Selim@Boreas.com.tr", "Parola123"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Boreas Mühendislik", result.Value!.OrganizationName);
        Assert.Equal("TRY", result.Value.Currency);
        Assert.Equal(1, result.Value.FiscalYearStartMonth);
        Assert.Equal(UserRole.Owner, result.Value.Role);
        Assert.Equal("selim@boreas.com.tr", result.Value.Email);
    }

    [Fact]
    public async Task Login_FiveFailures_LocksAccountFor15MinutesWithoutLeakingEmail()
    {
        var repo = new InMemoryAuthRepository();
        var clock = new MutableTimeProvider(FixedNow);
        var hasher = new PlainTestPasswordHasher();

        var register = new RegisterOrganizationHandler(repo, hasher, clock);
        await register.HandleAsync(
            new RegisterOrganizationCommand("Boreas", "TRY", 1, "Selim", "selim@boreas.com.tr", "Parola123"),
            CancellationToken.None);

        var login = new LoginHandler(repo, hasher, clock);

        var unknownEmail = await login.HandleAsync(new LoginCommand("yok@boreas.com.tr", "Parola123"), CancellationToken.None);
        Assert.False(unknownEmail.IsSuccess);
        Assert.Equal(ErrorCode.Unauthorized, unknownEmail.Error!.Code);
        Assert.Equal(LoginHandler.GenericInvalidCredentialsMessage, unknownEmail.Error.Message);

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var wrong = await login.HandleAsync(new LoginCommand("selim@boreas.com.tr", "Yanlis123"), CancellationToken.None);
            Assert.False(wrong.IsSuccess);
            Assert.Equal(ErrorCode.Unauthorized, wrong.Error!.Code);
            Assert.Equal(LoginHandler.GenericInvalidCredentialsMessage, wrong.Error.Message);
        }

        var fifth = await login.HandleAsync(new LoginCommand("selim@boreas.com.tr", "Yanlis123"), CancellationToken.None);
        Assert.False(fifth.IsSuccess);
        Assert.Equal(ErrorCode.LockedOut, fifth.Error!.Code);

        var duringLock = await login.HandleAsync(new LoginCommand("selim@boreas.com.tr", "Parola123"), CancellationToken.None);
        Assert.False(duringLock.IsSuccess);
        Assert.Equal(ErrorCode.LockedOut, duringLock.Error!.Code);

        clock.Advance(TimeSpan.FromMinutes(16));
        var afterLock = await login.HandleAsync(new LoginCommand("selim@boreas.com.tr", "Parola123"), CancellationToken.None);
        Assert.True(afterLock.IsSuccess);
    }

    internal sealed class PlainTestPasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"HASH::{password}";
        public bool Verify(string passwordHash, string providedPassword) => passwordHash == $"HASH::{providedPassword}";
    }

    internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    internal sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _now = utcNow;
        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
        public override DateTimeOffset GetUtcNow() => _now;
    }

    internal sealed class InMemoryAuthRepository(Guid? activeOrgId = null) : IAuthRepository
    {
        public List<Organization> Organizations { get; } = [];
        public List<User> Users { get; } = [];
        public Guid? ActiveOrgId { get; set; } = activeOrgId;

        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) =>
            Task.FromResult(Users.Any(u => u.NormalizedEmail == normalizedEmail));

        public Task<(User User, Organization Organization)?> FindUserByEmailForAuthAsync(
            string normalizedEmail,
            CancellationToken cancellationToken)
        {
            var user = Users.FirstOrDefault(u => u.NormalizedEmail == normalizedEmail);
            if (user is null)
            {
                return Task.FromResult<(User, Organization)?>(null);
            }

            var org = Organizations.First(o => o.Id == user.OrganizationId);
            return Task.FromResult<(User, Organization)?>((user, org));
        }

        public Task<(User User, Organization Organization)?> GetCurrentUserAndOrganizationAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            var user = Users.FirstOrDefault(u => u.Id == userId && u.OrganizationId == ActiveOrgId);
            if (user is null)
            {
                return Task.FromResult<(User, Organization)?>(null);
            }

            var org = Organizations.First(o => o.Id == user.OrganizationId);
            return Task.FromResult<(User, Organization)?>((user, org));
        }

        public Task<Organization?> GetCurrentOrganizationAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Organizations.FirstOrDefault(o => o.Id == ActiveOrgId));

        public Task<IReadOnlyList<User>> ListCurrentOrganizationUsersAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<User>>(Users.Where(u => u.OrganizationId == ActiveOrgId).ToArray());

        public Task<User?> FindCurrentOrganizationUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Id == userId && u.OrganizationId == ActiveOrgId));

        public Task<int> CountOwnersInCurrentOrganizationAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Users.Count(u => u.OrganizationId == ActiveOrgId && u.Role == UserRole.Owner));

        public Task AddOrganizationWithOwnerAsync(Organization organization, User owner, CancellationToken cancellationToken)
        {
            Organizations.Add(organization);
            Users.Add(owner);
            return Task.CompletedTask;
        }

        public Task AddUserAsync(User user, CancellationToken cancellationToken)
        {
            Users.Add(user);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
