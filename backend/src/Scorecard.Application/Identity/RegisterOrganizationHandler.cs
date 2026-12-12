using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Application.Identity;

public sealed class RegisterOrganizationHandler(
    IAuthRepository repository,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public async Task<Result<AuthenticatedUserDto>> HandleAsync(
        RegisterOrganizationCommand command,
        CancellationToken cancellationToken)
    {
        var passwordValidation = PasswordPolicy.Validate(command.Password);
        if (!passwordValidation.IsSuccess)
        {
            return Result<AuthenticatedUserDto>.Failure(
                passwordValidation.Error!.Code,
                passwordValidation.Error.Message);
        }

        var now = timeProvider.GetUtcNow();
        var orgResult = Organization.Create(
            command.OrganizationName,
            command.Currency,
            command.FiscalYearStartMonth,
            now);

        if (!orgResult.IsSuccess)
        {
            return Result<AuthenticatedUserDto>.Failure(orgResult.Error!.Code, orgResult.Error.Message);
        }

        var normalizedEmail = User.NormalizeEmail(command.Email ?? string.Empty);
        if (await repository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            return Result<AuthenticatedUserDto>.Failure(
                ErrorCode.Conflict,
                "Bu e-posta adresi ile kayıtlı bir hesap zaten mevcut.");
        }

        var passwordHash = passwordHasher.Hash(command.Password);
        var userResult = User.CreateLocal(
            orgResult.Value!.Id,
            command.FullName,
            command.Email ?? string.Empty,
            passwordHash,
            UserRole.Owner,
            now);

        if (!userResult.IsSuccess)
        {
            return Result<AuthenticatedUserDto>.Failure(userResult.Error!.Code, userResult.Error.Message);
        }

        await repository.AddOrganizationWithOwnerAsync(orgResult.Value, userResult.Value!, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Result<AuthenticatedUserDto>.Success(MapDto(userResult.Value!, orgResult.Value));
    }

    internal static AuthenticatedUserDto MapDto(User user, Organization org) =>
        new(
            user.Id,
            org.Id,
            org.Name,
            org.Currency,
            org.FiscalYearStartMonth,
            user.FullName,
            user.Email,
            user.Role,
            user.Role.ToDisplayName(),
            user.AuthProvider);
}
