using Microsoft.AspNetCore.Authorization;
using Scorecard.Domain.Identity;

namespace Scorecard.Api.Security;

public static class AuthorizationPolicies
{
    public const string OwnerOnly = "OwnerOnly";
    public const string CanWrite = "CanWrite";
    public const string CanManageSales = "CanManageSales";

    public static void Configure(AuthorizationOptions options)
    {
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        options.AddPolicy(OwnerOnly, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(nameof(UserRole.Owner)));

        options.AddPolicy(CanWrite, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(
                    nameof(UserRole.Owner),
                    nameof(UserRole.Sales),
                    nameof(UserRole.Finance)));

        options.AddPolicy(CanManageSales, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(
                    nameof(UserRole.Owner),
                    nameof(UserRole.Sales)));
    }
}
