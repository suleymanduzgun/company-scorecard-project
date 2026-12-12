using Scorecard.Application.Identity;
using Scorecard.Application.Tenancy;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Xunit;

namespace Scorecard.Application.Tests;

public sealed class ManageUsersHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AddUser_DuplicateEmailCaseInsensitive_Rejected()
    {
        var repo = new AuthHandlersTests.InMemoryAuthRepository();
        var hasher = new AuthHandlersTests.PlainTestPasswordHasher();
        var clock = new AuthHandlersTests.FixedTimeProvider(FixedNow);

        var register = new RegisterOrganizationHandler(repo, hasher, clock);
        var registered = await register.HandleAsync(
            new RegisterOrganizationCommand("Boreas", "TRY", 1, "Selim", "selim@boreas.com.tr", "Parola123"),
            CancellationToken.None);

        repo.ActiveOrgId = registered.Value!.OrganizationId;
        var tenant = new FakeTenantContext(true, registered.Value.OrganizationId, registered.Value.UserId, UserRole.Owner);
        var handler = new ManageUsersHandler(repo, tenant, hasher, clock);

        var duplicate = await handler.AddUserAsync(
            new AddUserCommand("Başka Biri", "SELIM@BOREAS.COM.TR", "Sales", "Parola123"),
            CancellationToken.None);

        Assert.False(duplicate.IsSuccess);
        Assert.Equal(ErrorCode.Conflict, duplicate.Error!.Code);
    }

    [Fact]
    public async Task UpdateRole_LastOwnerDemotion_Rejected()
    {
        var repo = new AuthHandlersTests.InMemoryAuthRepository();
        var hasher = new AuthHandlersTests.PlainTestPasswordHasher();
        var clock = new AuthHandlersTests.FixedTimeProvider(FixedNow);

        var register = new RegisterOrganizationHandler(repo, hasher, clock);
        var registered = await register.HandleAsync(
            new RegisterOrganizationCommand("Boreas", "TRY", 1, "Selim", "selim@boreas.com.tr", "Parola123"),
            CancellationToken.None);

        repo.ActiveOrgId = registered.Value!.OrganizationId;
        var tenant = new FakeTenantContext(true, registered.Value.OrganizationId, registered.Value.UserId, UserRole.Owner);
        var handler = new ManageUsersHandler(repo, tenant, hasher, clock);

        var demote = await handler.UpdateUserRoleAsync(
            new UpdateUserRoleCommand(registered.Value.UserId, "Finance"),
            CancellationToken.None);

        Assert.False(demote.IsSuccess);
        Assert.Equal(ErrorCode.Conflict, demote.Error!.Code);
    }

    private sealed record FakeTenantContext(
        bool IsAuthenticated,
        Guid? OrganizationId,
        Guid? UserId,
        UserRole? Role) : ITenantContext;
}
