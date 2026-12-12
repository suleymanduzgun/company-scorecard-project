using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Xunit;

namespace Scorecard.Domain.Tests;

public sealed class PasswordPolicyAndRoleTests
{
    [Theory]
    [InlineData("")]
    [InlineData("abc1234")]
    [InlineData("abcdefgh")]
    [InlineData("12345678")]
    public void Validate_WeakPasswords_Rejected(string weakPassword)
    {
        var result = PasswordPolicy.Validate(weakPassword);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCode.Validation, result.Error!.Code);
    }

    [Theory]
    [InlineData("Parola12")]
    [InlineData("Sirket2026!")]
    public void Validate_StrongPasswords_Accepted(string validPassword)
    {
        var result = PasswordPolicy.Validate(validPassword);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Role_Permissions_MatchDomainRules()
    {
        Assert.True(UserRole.Owner.CanManageOrganization());
        Assert.True(UserRole.Owner.CanWrite());
        Assert.False(UserRole.Sales.CanManageOrganization());
        Assert.True(UserRole.Sales.CanWrite());
        Assert.False(UserRole.Finance.CanManageOrganization());
        Assert.True(UserRole.Finance.CanWrite());
        Assert.False(UserRole.Viewer.CanManageOrganization());
        Assert.False(UserRole.Viewer.CanWrite());
    }

    [Fact]
    public void User_ChangeRole_PreventsDemotingLastOwner()
    {
        var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        var user = User.CreateLocal(Guid.CreateVersion7(), "Selim Boreas", "Selim@Boreas.com.tr", "hash", UserRole.Owner, now).Value!;

        var blocked = user.ChangeRole(UserRole.Finance, activeOwnerCount: 1);
        Assert.False(blocked.IsSuccess);
        Assert.Equal(ErrorCode.Conflict, blocked.Error!.Code);
        Assert.Equal(UserRole.Owner, user.Role);

        var allowed = user.ChangeRole(UserRole.Finance, activeOwnerCount: 2);
        Assert.True(allowed.IsSuccess);
        Assert.Equal(UserRole.Finance, user.Role);
    }
}
