using Scorecard.Application.Tenancy;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;

namespace Scorecard.Application.Identity;

public sealed class ManageUsersHandler(
    IAuthRepository repository,
    ITenantContext tenantContext,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public async Task<Result<OrganizationDto>> GetOrganizationAsync(CancellationToken cancellationToken)
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null)
        {
            return Result<OrganizationDto>.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        var org = await repository.GetCurrentOrganizationAsync(cancellationToken);
        if (org is null)
        {
            return Result<OrganizationDto>.Failure(ErrorCode.NotFound, "Kurum bulunamadı.");
        }

        return Result<OrganizationDto>.Success(
            new OrganizationDto(org.Id, org.Name, org.Currency, org.FiscalYearStartMonth));
    }

    public async Task<Result<IReadOnlyList<OrganizationUserDto>>> ListUsersAsync(CancellationToken cancellationToken)
    {
        var authz = EnsureOwner();
        if (!authz.IsSuccess)
        {
            return Result<IReadOnlyList<OrganizationUserDto>>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        var users = await repository.ListCurrentOrganizationUsersAsync(cancellationToken);
        var dtos = users
            .OrderBy(u => u.CreatedAtUtc)
            .Select(MapUserDto)
            .ToArray();

        return Result<IReadOnlyList<OrganizationUserDto>>.Success(dtos);
    }

    public async Task<Result<OrganizationUserDto>> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var authz = EnsureOwner();
        if (!authz.IsSuccess)
        {
            return Result<OrganizationUserDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        var user = await repository.FindCurrentOrganizationUserByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<OrganizationUserDto>.Failure(ErrorCode.NotFound, "Kullanıcı bulunamadı.");
        }

        return Result<OrganizationUserDto>.Success(MapUserDto(user));
    }

    public async Task<Result<OrganizationUserDto>> AddUserAsync(
        AddUserCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureOwner();
        if (!authz.IsSuccess)
        {
            return Result<OrganizationUserDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        if (!UserRoleExtensions.TryParseRole(command.Role, out var parsedRole))
        {
            return Result<OrganizationUserDto>.Failure(ErrorCode.Validation, "Geçersiz rol değeri.");
        }

        var passwordValidation = PasswordPolicy.Validate(command.Password);
        if (!passwordValidation.IsSuccess)
        {
            return Result<OrganizationUserDto>.Failure(
                passwordValidation.Error!.Code,
                passwordValidation.Error.Message);
        }

        var normalizedEmail = User.NormalizeEmail(command.Email ?? string.Empty);
        if (await repository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            return Result<OrganizationUserDto>.Failure(
                ErrorCode.Conflict,
                "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");
        }

        var passwordHash = passwordHasher.Hash(command.Password);
        var userResult = User.CreateLocal(
            tenantContext.OrganizationId!.Value,
            command.FullName,
            command.Email ?? string.Empty,
            passwordHash,
            parsedRole,
            timeProvider.GetUtcNow());

        if (!userResult.IsSuccess)
        {
            return Result<OrganizationUserDto>.Failure(userResult.Error!.Code, userResult.Error.Message);
        }

        await repository.AddUserAsync(userResult.Value!, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Result<OrganizationUserDto>.Success(MapUserDto(userResult.Value!));
    }

    public async Task<Result<OrganizationUserDto>> UpdateUserRoleAsync(
        UpdateUserRoleCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureOwner();
        if (!authz.IsSuccess)
        {
            return Result<OrganizationUserDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        if (!UserRoleExtensions.TryParseRole(command.Role, out var newRole))
        {
            return Result<OrganizationUserDto>.Failure(ErrorCode.Validation, "Geçersiz rol değeri.");
        }

        var targetUser = await repository.FindCurrentOrganizationUserByIdAsync(command.UserId, cancellationToken);
        if (targetUser is null)
        {
            return Result<OrganizationUserDto>.Failure(ErrorCode.NotFound, "Kullanıcı bulunamadı.");
        }

        var ownerCount = await repository.CountOwnersInCurrentOrganizationAsync(cancellationToken);
        var roleChange = targetUser.ChangeRole(newRole, ownerCount);
        if (!roleChange.IsSuccess)
        {
            return Result<OrganizationUserDto>.Failure(roleChange.Error!.Code, roleChange.Error.Message);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result<OrganizationUserDto>.Success(MapUserDto(targetUser));
    }

    private Result EnsureOwner()
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null || tenantContext.Role is null)
        {
            return Result.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        if (!tenantContext.Role.Value.CanManageOrganization())
        {
            return Result.Failure(
                ErrorCode.Forbidden,
                "Bu işlem yalnızca Kurum Sahibi yetkisine açıktır.");
        }

        return Result.Success();
    }

    private static OrganizationUserDto MapUserDto(User user) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.Role.ToDisplayName(),
            user.AuthProvider,
            user.CreatedAtUtc);
}
