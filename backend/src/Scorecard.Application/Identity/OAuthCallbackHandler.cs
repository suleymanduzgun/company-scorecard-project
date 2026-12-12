using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;

namespace Scorecard.Application.Identity;

public sealed class OAuthCallbackHandler(
    IOAuthProviderClient oauthProviderClient,
    IAuthRepository repository)
{
    public async Task<Result<OAuthCallbackOutcome>> HandleAsync(
        AuthProvider provider,
        string code,
        string redirectUri,
        CancellationToken cancellationToken)
    {
        if (!oauthProviderClient.IsConfigured(provider))
        {
            return Result<OAuthCallbackOutcome>.Failure(
                ErrorCode.ProviderNotConfigured,
                "Bu giriş yöntemi bu ortamda yapılandırılmamış.");
        }

        var identityResult = await oauthProviderClient.ExchangeCodeAsync(
            provider,
            code,
            redirectUri,
            cancellationToken);

        if (!identityResult.IsSuccess)
        {
            return Result<OAuthCallbackOutcome>.Failure(
                identityResult.Error!.Code,
                identityResult.Error.Message);
        }

        var identity = identityResult.Value!;
        var normalizedEmail = User.NormalizeEmail(identity.Email);
        var existing = await repository.FindUserByEmailForAuthAsync(normalizedEmail, cancellationToken);

        if (existing is not null)
        {
            var (user, org) = existing.Value;
            user.LinkExternalProvider(provider, identity.Subject);
            user.RecordSuccessfulLogin();
            await repository.SaveChangesAsync(cancellationToken);

            return Result<OAuthCallbackOutcome>.Success(
                new OAuthCallbackOutcome(
                    RequiresOrganizationSetup: false,
                    AuthenticatedUser: RegisterOrganizationHandler.MapDto(user, org),
                    PendingIdentity: null));
        }

        return Result<OAuthCallbackOutcome>.Success(
            new OAuthCallbackOutcome(
                RequiresOrganizationSetup: true,
                AuthenticatedUser: null,
                PendingIdentity: identity));
    }
}
