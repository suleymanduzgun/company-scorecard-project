using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Scorecard.Api.Security;
using Scorecard.Application.Identity;
using Scorecard.Application.Tenancy;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;

namespace Scorecard.Api.Endpoints;

public static class AuthEndpoints
{
    private const string PendingOAuthProtectorPurpose = "Scorecard.OAuth.PendingRegistration.v1";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth");

        group.MapPost("/register", async (
            RegisterOrganizationCommand command,
            RegisterOrganizationHandler handler,
            HttpContext httpContext,
            IHostEnvironment env,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToProblem(result.Error!);
            }

            await AuthCookieHelper.SignInAsync(httpContext, result.Value!, env.IsDevelopment());
            return Results.Created("/api/v1/auth/me", result.Value);
        })
        .AllowAnonymous();

        group.MapPost("/login", async (
            LoginCommand command,
            LoginHandler handler,
            HttpContext httpContext,
            IHostEnvironment env,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToProblem(result.Error!);
            }

            await AuthCookieHelper.SignInAsync(httpContext, result.Value!, env.IsDevelopment());
            return Results.Ok(result.Value);
        })
        .AllowAnonymous();

        group.MapPost("/logout", async (HttpContext httpContext) =>
        {
            await AuthCookieHelper.SignOutAsync(httpContext);
            return Results.NoContent();
        })
        .RequireAuthorization();

        group.MapGet("/me", async (
            ITenantContext tenantContext,
            IAuthRepository repository,
            HttpContext httpContext,
            IHostEnvironment env,
            CancellationToken cancellationToken) =>
        {
            if (!tenantContext.IsAuthenticated || tenantContext.UserId is null)
            {
                return Results.Problem(
                    title: "Oturum gerekli",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var found = await repository.GetCurrentUserAndOrganizationAsync(
                tenantContext.UserId.Value,
                cancellationToken);

            if (found is null)
            {
                await AuthCookieHelper.SignOutAsync(httpContext);
                return Results.Problem(
                    title: "Oturum geçersiz",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            if (string.IsNullOrWhiteSpace(httpContext.Request.Cookies[AuthCookieHelper.CsrfCookieName]))
            {
                AuthCookieHelper.IssueCsrfCookie(httpContext, env.IsDevelopment());
            }

            var (user, org) = found.Value;
            return Results.Ok(new AuthenticatedUserDto(
                user.Id,
                org.Id,
                org.Name,
                org.Currency,
                org.FiscalYearStartMonth,
                user.FullName,
                user.Email,
                user.Role,
                user.Role.ToDisplayName(),
                user.AuthProvider));
        })
        .RequireAuthorization();

        group.MapGet("/oauth/{provider}/start", (
            string provider,
            IOAuthProviderClient oauthClient,
            HttpContext httpContext,
            IHostEnvironment env) =>
        {
            if (!TryParseOAuthProvider(provider, out var authProvider))
            {
                return RedirectWithError("Desteklenmeyen giriş sağlayıcısı.");
            }

            var state = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
            var redirectUri = BuildCallbackUri(httpContext, provider);
            var urlResult = oauthClient.BuildAuthorizationUrl(authProvider, state, redirectUri);
            if (!urlResult.IsSuccess)
            {
                return RedirectWithError(urlResult.Error!.Message);
            }

            httpContext.Response.Cookies.Append(
                AuthCookieHelper.OAuthStateCookieName,
                $"{authProvider}:{state}",
                new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = AuthCookieHelper.ShouldUseSecureCookie(httpContext, env.IsDevelopment()),
                    MaxAge = TimeSpan.FromMinutes(10),
                    Path = "/"
                });

            return Results.Redirect(urlResult.Value!);
        })
        .AllowAnonymous();

        group.MapGet("/oauth/{provider}/callback", async (
            string provider,
            string? code,
            string? state,
            string? error,
            OAuthCallbackHandler handler,
            IDataProtectionProvider dataProtectionProvider,
            HttpContext httpContext,
            IHostEnvironment env,
            CancellationToken cancellationToken) =>
        {
            if (!TryParseOAuthProvider(provider, out var authProvider))
            {
                return RedirectWithError("Desteklenmeyen giriş sağlayıcısı.");
            }

            if (!string.IsNullOrWhiteSpace(error))
            {
                httpContext.Response.Cookies.Delete(AuthCookieHelper.OAuthStateCookieName);
                return RedirectWithError("Dış giriş iptal edildi veya tamamlanamadı.");
            }

            var expectedState = httpContext.Request.Cookies[AuthCookieHelper.OAuthStateCookieName];
            httpContext.Response.Cookies.Delete(AuthCookieHelper.OAuthStateCookieName);

            if (string.IsNullOrWhiteSpace(state) ||
                string.IsNullOrWhiteSpace(expectedState) ||
                !FixedTimeStringEquals(expectedState, $"{authProvider}:{state}"))
            {
                return RedirectWithError("Güvenlik doğrulaması (state) başarısız oldu. Lütfen tekrar deneyin.");
            }

            var redirectUri = BuildCallbackUri(httpContext, provider);
            var outcome = await handler.HandleAsync(authProvider, code ?? string.Empty, redirectUri, cancellationToken);
            if (!outcome.IsSuccess)
            {
                return RedirectWithError(outcome.Error!.Message);
            }

            if (!outcome.Value!.RequiresOrganizationSetup)
            {
                await AuthCookieHelper.SignInAsync(httpContext, outcome.Value.AuthenticatedUser!, env.IsDevelopment());
                return Results.Redirect("/");
            }

            var protector = dataProtectionProvider
                .CreateProtector(PendingOAuthProtectorPurpose)
                .ToTimeLimitedDataProtector();
            var payload = JsonSerializer.Serialize(outcome.Value.PendingIdentity);
            var protectedPayload = protector.Protect(payload, TimeSpan.FromMinutes(15));

            httpContext.Response.Cookies.Append(
                AuthCookieHelper.OAuthPendingCookieName,
                protectedPayload,
                new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = AuthCookieHelper.ShouldUseSecureCookie(httpContext, env.IsDevelopment()),
                    MaxAge = TimeSpan.FromMinutes(15),
                    Path = "/"
                });

            return Results.Redirect("/?oauth=complete-org");
        })
        .AllowAnonymous();

        group.MapGet("/oauth/pending", (
            IDataProtectionProvider dataProtectionProvider,
            HttpContext httpContext) =>
        {
            var identity = ReadPendingIdentity(dataProtectionProvider, httpContext);
            if (identity is null)
            {
                return Results.Problem(
                    title: "Bekleyen kayıt bulunamadı",
                    detail: "Dış giriş oturumu süresi dolmuş olabilir. Lütfen tekrar giriş yapın.",
                    statusCode: StatusCodes.Status404NotFound);
            }

            return Results.Ok(new
            {
                provider = identity.Provider.ToString(),
                email = identity.Email,
                fullName = identity.FullName
            });
        })
        .AllowAnonymous();

        group.MapPost("/oauth/complete-registration", async (
            CompleteOAuthRequest request,
            CompleteOAuthRegistrationHandler handler,
            IDataProtectionProvider dataProtectionProvider,
            HttpContext httpContext,
            IHostEnvironment env,
            CancellationToken cancellationToken) =>
        {
            var pending = ReadPendingIdentity(dataProtectionProvider, httpContext);
            if (pending is null)
            {
                return Results.Problem(
                    title: "Bekleyen dış giriş bulunamadı",
                    detail: "Lütfen Google veya Microsoft ile giriş işlemini yeniden başlatın.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var result = await handler.HandleAsync(
                new CompleteOAuthRegistrationCommand(
                    pending.Provider,
                    pending.Subject,
                    pending.Email,
                    string.IsNullOrWhiteSpace(request.FullName) ? pending.FullName : request.FullName,
                    request.OrganizationName,
                    request.Currency,
                    request.FiscalYearStartMonth),
                cancellationToken);

            if (!result.IsSuccess)
            {
                return ToProblem(result.Error!);
            }

            httpContext.Response.Cookies.Delete(AuthCookieHelper.OAuthPendingCookieName);
            await AuthCookieHelper.SignInAsync(httpContext, result.Value!, env.IsDevelopment());
            return Results.Created("/api/v1/auth/me", result.Value);
        })
        .AllowAnonymous();

        return endpoints;
    }

    internal static IResult ToProblem(DomainError error)
    {
        var (statusCode, title) = error.Code switch
        {
            ErrorCode.Validation => (StatusCodes.Status400BadRequest, "Doğrulama hatası"),
            ErrorCode.Unauthorized => (StatusCodes.Status401Unauthorized, "Kimlik doğrulama başarısız"),
            ErrorCode.Forbidden => (StatusCodes.Status403Forbidden, "Yetkisiz işlem"),
            ErrorCode.NotFound => (StatusCodes.Status404NotFound, "Kayıt bulunamadı"),
            ErrorCode.Conflict => (StatusCodes.Status409Conflict, "Çakışma"),
            ErrorCode.LockedOut => (StatusCodes.Status423Locked, "Hesap geçici olarak kilitlendi"),
            ErrorCode.ProviderNotConfigured => (StatusCodes.Status503ServiceUnavailable, "Sağlayıcı yapılandırılmamış"),
            _ => (StatusCodes.Status400BadRequest, "İstek işlenemedi")
        };

        return Results.Problem(title: title, detail: error.Message, statusCode: statusCode);
    }

    private static IResult RedirectWithError(string message) =>
        Results.Redirect($"/?authError={Uri.EscapeDataString(message)}");

    private static string BuildCallbackUri(HttpContext httpContext, string provider) =>
        $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/v1/auth/oauth/{provider.ToLowerInvariant()}/callback";

    private static bool TryParseOAuthProvider(string provider, out AuthProvider authProvider)
    {
        switch (provider.Trim().ToLowerInvariant())
        {
            case "google":
                authProvider = AuthProvider.Google;
                return true;
            case "microsoft":
                authProvider = AuthProvider.Microsoft;
                return true;
            default:
                authProvider = default;
                return false;
        }
    }

    private static OAuthExternalIdentity? ReadPendingIdentity(
        IDataProtectionProvider dataProtectionProvider,
        HttpContext httpContext)
    {
        var raw = httpContext.Request.Cookies[AuthCookieHelper.OAuthPendingCookieName];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            var protector = dataProtectionProvider
                .CreateProtector(PendingOAuthProtectorPurpose)
                .ToTimeLimitedDataProtector();
            var json = protector.Unprotect(raw);
            return JsonSerializer.Deserialize<OAuthExternalIdentity>(json);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool FixedTimeStringEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length &&
               CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    public sealed record CompleteOAuthRequest(
        string OrganizationName,
        string? Currency,
        int? FiscalYearStartMonth,
        string? FullName);
}
