using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Scorecard.Application.Identity;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;

namespace Scorecard.Infrastructure.Identity;

public sealed class OAuthProviderClient(
    IHttpClientFactory httpClientFactory,
    IOptions<OAuthOptions> options) : IOAuthProviderClient
{
    public bool IsConfigured(AuthProvider provider) => GetSettings(provider)?.IsConfigured == true;

    public Result<string> BuildAuthorizationUrl(AuthProvider provider, string state, string redirectUri)
    {
        var settings = GetSettings(provider);
        if (settings is null || !settings.IsConfigured)
        {
            return Result<string>.Failure(
                ErrorCode.ProviderNotConfigured,
                "Bu giriş yöntemi bu ortamda yapılandırılmamış.");
        }

        var encodedRedirect = Uri.EscapeDataString(redirectUri);
        var encodedState = Uri.EscapeDataString(state);
        var encodedClientId = Uri.EscapeDataString(settings.ClientId);

        var url = provider switch
        {
            AuthProvider.Google =>
                $"https://accounts.google.com/o/oauth2/v2/auth?client_id={encodedClientId}&redirect_uri={encodedRedirect}&response_type=code&scope=openid%20email%20profile&state={encodedState}&prompt=select_account",
            AuthProvider.Microsoft =>
                $"https://login.microsoftonline.com/common/oauth2/v2.0/authorize?client_id={encodedClientId}&redirect_uri={encodedRedirect}&response_type=code&scope=openid%20email%20profile%20User.Read&state={encodedState}&prompt=select_account",
            _ => string.Empty
        };

        return string.IsNullOrEmpty(url)
            ? Result<string>.Failure(ErrorCode.Validation, "Desteklenmeyen kimlik sağlayıcı.")
            : Result<string>.Success(url);
    }

    public async Task<Result<OAuthExternalIdentity>> ExchangeCodeAsync(
        AuthProvider provider,
        string code,
        string redirectUri,
        CancellationToken cancellationToken)
    {
        var settings = GetSettings(provider);
        if (settings is null || !settings.IsConfigured)
        {
            return Result<OAuthExternalIdentity>.Failure(
                ErrorCode.ProviderNotConfigured,
                "Bu giriş yöntemi bu ortamda yapılandırılmamış.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<OAuthExternalIdentity>.Failure(
                ErrorCode.Unauthorized,
                "Dış kimlik doğrulama tamamlanamadı.");
        }

        var tokenEndpoint = provider switch
        {
            AuthProvider.Google => "https://oauth2.googleapis.com/token",
            AuthProvider.Microsoft => "https://login.microsoftonline.com/common/oauth2/v2.0/token",
            _ => string.Empty
        };

        var userInfoEndpoint = provider switch
        {
            AuthProvider.Google => "https://openidconnect.googleapis.com/v1/userinfo",
            AuthProvider.Microsoft => "https://graph.microsoft.com/oidc/userinfo",
            _ => string.Empty
        };

        try
        {
            var client = httpClientFactory.CreateClient(nameof(OAuthProviderClient));
            using var tokenContent = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = settings.ClientId,
                ["client_secret"] = settings.ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = redirectUri,
                ["grant_type"] = "authorization_code"
            });

            using var tokenResponse = await client.PostAsync(tokenEndpoint, tokenContent, cancellationToken);
            if (!tokenResponse.IsSuccessStatusCode)
            {
                return Result<OAuthExternalIdentity>.Failure(
                    ErrorCode.Unauthorized,
                    "Dış kimlik doğrulama başarısız oldu.");
            }

            using var tokenDoc = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync(cancellationToken));
            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var accessTokenEl) ||
                string.IsNullOrWhiteSpace(accessTokenEl.GetString()))
            {
                return Result<OAuthExternalIdentity>.Failure(
                    ErrorCode.Unauthorized,
                    "Dış kimlik doğrulama yanıtı geçersiz.");
            }

            using var userRequest = new HttpRequestMessage(HttpMethod.Get, userInfoEndpoint);
            userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessTokenEl.GetString());

            using var userResponse = await client.SendAsync(userRequest, cancellationToken);
            if (!userResponse.IsSuccessStatusCode)
            {
                return Result<OAuthExternalIdentity>.Failure(
                    ErrorCode.Unauthorized,
                    "Kullanıcı profil bilgileri alınamadı.");
            }

            using var userDoc = JsonDocument.Parse(await userResponse.Content.ReadAsStringAsync(cancellationToken));
            var root = userDoc.RootElement;
            var subject = root.TryGetProperty("sub", out var subEl) ? subEl.GetString() : null;
            var email = root.TryGetProperty("email", out var emailEl) ? emailEl.GetString() : null;
            var name = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : email;

            if (root.TryGetProperty("email_verified", out var verifiedEl) &&
                verifiedEl.ValueKind == JsonValueKind.False)
            {
                return Result<OAuthExternalIdentity>.Failure(
                    ErrorCode.Unauthorized,
                    "Sağlayıcıdaki e-posta adresi doğrulanmamış.");
            }

            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
            {
                return Result<OAuthExternalIdentity>.Failure(
                    ErrorCode.Unauthorized,
                    "Sağlayıcıdan geçerli e-posta bilgisi alınamadı.");
            }

            return Result<OAuthExternalIdentity>.Success(
                new OAuthExternalIdentity(provider, subject, email, string.IsNullOrWhiteSpace(name) ? email : name));
        }
        catch (Exception)
        {
            return Result<OAuthExternalIdentity>.Failure(
                ErrorCode.Unauthorized,
                "Dış kimlik sağlayıcı ile iletişim kurulamadı.");
        }
    }

    private OAuthProviderSettings? GetSettings(AuthProvider provider) => provider switch
    {
        AuthProvider.Google => options.Value.Google,
        AuthProvider.Microsoft => options.Value.Microsoft,
        _ => null
    };
}
