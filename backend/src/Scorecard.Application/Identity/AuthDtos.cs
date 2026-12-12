using System.Text.Json.Serialization;
using Scorecard.Domain.Identity;

namespace Scorecard.Application.Identity;

public sealed record AuthenticatedUserDto(
    Guid UserId,
    Guid OrganizationId,
    string OrganizationName,
    string Currency,
    int FiscalYearStartMonth,
    string FullName,
    string Email,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] UserRole Role,
    string RoleDisplayName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] AuthProvider AuthProvider);

public sealed record OrganizationDto(
    Guid Id,
    string Name,
    string Currency,
    int FiscalYearStartMonth);

public sealed record OrganizationUserDto(
    Guid Id,
    string FullName,
    string Email,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] UserRole Role,
    string RoleDisplayName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] AuthProvider AuthProvider,
    DateTimeOffset CreatedAtUtc);

public sealed record RegisterOrganizationCommand(
    string OrganizationName,
    string? Currency,
    int? FiscalYearStartMonth,
    string FullName,
    string Email,
    string Password);

public sealed record LoginCommand(string Email, string Password);

public sealed record CompleteOAuthRegistrationCommand(
    AuthProvider Provider,
    string Subject,
    string Email,
    string FullName,
    string OrganizationName,
    string? Currency,
    int? FiscalYearStartMonth);

public sealed record AddUserCommand(
    string FullName,
    string Email,
    string Role,
    string Password);

public sealed record UpdateUserRoleCommand(Guid UserId, string Role);

public sealed record OAuthCallbackOutcome(
    bool RequiresOrganizationSetup,
    AuthenticatedUserDto? AuthenticatedUser,
    OAuthExternalIdentity? PendingIdentity);
