using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Application.Identity;

public sealed class CompleteOAuthRegistrationHandler(
    IAuthRepository repository,
    TimeProvider timeProvider)
{
    public async Task<Result<AuthenticatedUserDto>> HandleAsync(
        CompleteOAuthRegistrationCommand command,
        CancellationToken cancellationToken)
    {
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

        var normalizedEmail = User.NormalizeEmail(command.Email);
        if (await repository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            return Result<AuthenticatedUserDto>.Failure(
                ErrorCode.Conflict,
                "Bu e-posta adresi ile kayıtlı bir hesap zaten mevcut.");
        }

        var userResult = User.CreateExternal(
            orgResult.Value!.Id,
            command.FullName,
            command.Email,
            command.Provider,
            command.Subject,
            UserRole.Owner,
            now);

        if (!userResult.IsSuccess)
        {
            return Result<AuthenticatedUserDto>.Failure(userResult.Error!.Code, userResult.Error.Message);
        }

        await repository.AddOrganizationWithOwnerAsync(orgResult.Value, userResult.Value!, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Result<AuthenticatedUserDto>.Success(
            RegisterOrganizationHandler.MapDto(userResult.Value!, orgResult.Value));
    }
}
