using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;

namespace Scorecard.Application.Identity;

public sealed class LoginHandler(
    IAuthRepository repository,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public const string GenericInvalidCredentialsMessage = "E-posta veya parola hatalı.";
    public const string AccountLockedMessage =
        "Art arda çok fazla başarısız giriş denemesi yapıldı. Hesabınız 15 dakika süreyle kilitlendi.";

    public async Task<Result<AuthenticatedUserDto>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrEmpty(command.Password))
        {
            return Result<AuthenticatedUserDto>.Failure(ErrorCode.Unauthorized, GenericInvalidCredentialsMessage);
        }

        var normalizedEmail = User.NormalizeEmail(command.Email);
        var found = await repository.FindUserByEmailForAuthAsync(normalizedEmail, cancellationToken);
        if (found is null)
        {
            return Result<AuthenticatedUserDto>.Failure(ErrorCode.Unauthorized, GenericInvalidCredentialsMessage);
        }

        var (user, org) = found.Value;
        var now = timeProvider.GetUtcNow();

        if (user.IsLockedOut(now))
        {
            return Result<AuthenticatedUserDto>.Failure(ErrorCode.LockedOut, AccountLockedMessage);
        }

        if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
            !passwordHasher.Verify(user.PasswordHash, command.Password))
        {
            user.RecordFailedLogin(now);
            await repository.SaveChangesAsync(cancellationToken);

            if (user.IsLockedOut(now))
            {
                return Result<AuthenticatedUserDto>.Failure(ErrorCode.LockedOut, AccountLockedMessage);
            }

            return Result<AuthenticatedUserDto>.Failure(ErrorCode.Unauthorized, GenericInvalidCredentialsMessage);
        }

        user.RecordSuccessfulLogin();
        await repository.SaveChangesAsync(cancellationToken);

        return Result<AuthenticatedUserDto>.Success(RegisterOrganizationHandler.MapDto(user, org));
    }
}
