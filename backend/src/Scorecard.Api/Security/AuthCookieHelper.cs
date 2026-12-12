using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Scorecard.Application.Identity;

namespace Scorecard.Api.Security;

public static class AuthCookieHelper
{
    public const string SessionCookieName = "scorecard_session";
    public const string CsrfCookieName = "scorecard_csrf";
    public const string CsrfHeaderName = "X-CSRF-Token";
    public const string OAuthStateCookieName = "scorecard_oauth_state";
    public const string OAuthPendingCookieName = "scorecard_oauth_pending";

    public static async Task SignInAsync(
        HttpContext httpContext,
        AuthenticatedUserDto user,
        bool isDevelopment)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(HttpTenantContext.OrganizationIdClaim, user.OrganizationId.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                AllowRefresh = true
            });

        IssueCsrfCookie(httpContext, isDevelopment);
    }

    public static async Task SignOutAsync(HttpContext httpContext)
    {
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        httpContext.Response.Cookies.Delete(CsrfCookieName);
        httpContext.Response.Cookies.Delete(OAuthPendingCookieName);
    }

    public static bool ShouldUseSecureCookie(HttpContext httpContext, bool isDevelopment) =>
        !isDevelopment || httpContext.Request.IsHttps;

    public static string IssueCsrfCookie(HttpContext httpContext, bool isDevelopment)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        httpContext.Response.Cookies.Append(
            CsrfCookieName,
            token,
            new CookieOptions
            {
                HttpOnly = false,
                SameSite = SameSiteMode.Lax,
                Secure = ShouldUseSecureCookie(httpContext, isDevelopment),
                Path = "/"
            });
        return token;
    }
}
