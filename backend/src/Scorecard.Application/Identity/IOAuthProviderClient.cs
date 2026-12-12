using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;

namespace Scorecard.Application.Identity;

public sealed record OAuthExternalIdentity(
    AuthProvider Provider,
    string Subject,
    string Email,
    string FullName);

public interface IOAuthProviderClient
{
    bool IsConfigured(AuthProvider provider);
    Result<string> BuildAuthorizationUrl(AuthProvider provider, string state, string redirectUri);
    Task<Result<OAuthExternalIdentity>> ExchangeCodeAsync(
        AuthProvider provider,
        string code,
        string redirectUri,
        CancellationToken cancellationToken);
}
