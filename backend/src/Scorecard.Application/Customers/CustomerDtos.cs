namespace Scorecard.Application.Customers;

public sealed record CustomerDto(
    Guid Id,
    string Name,
    string? ContactInfo,
    string[] Tags,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateCustomerCommand(
    string Name,
    string? ContactInfo,
    string[]? Tags);

public sealed record UpdateCustomerCommand(
    Guid Id,
    string Name,
    string? ContactInfo,
    string[]? Tags);
