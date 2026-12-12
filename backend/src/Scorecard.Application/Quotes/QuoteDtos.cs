using System.Text.Json.Serialization;
using Scorecard.Domain.Quotes;

namespace Scorecard.Application.Quotes;

public sealed record QuoteRevisionDto(
    Guid Id,
    int RevisionNumber,
    string RevisionLabel,
    decimal Amount,
    string? ScopeNote,
    DateTimeOffset CreatedAtUtc);

public sealed record QuoteDto(
    Guid Id,
    string QuoteNumber,
    Guid CustomerId,
    string CustomerName,
    Guid OwnerUserId,
    string OwnerUserName,
    string Title,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] QuoteStatus Status,
    string StatusDisplayName,
    decimal CurrentAmount,
    int CurrentRevisionNumber,
    string CurrentRevisionLabel,
    int? AgeDays,
    DateOnly? ValidUntil,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] LossReason? LossReason,
    string? LossReasonDisplayName,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    IReadOnlyList<QuoteRevisionDto> Revisions);

public sealed record PipelineSummaryDto(
    decimal OpenTotalAmount,
    int OpenCount,
    int WonCount,
    decimal WonTotalAmount,
    int LostCount,
    decimal LostTotalAmount,
    decimal? WinRateByCountPercent,
    decimal? WinRateByAmountPercent);

public sealed record QuotesPipelineDto(
    PipelineSummaryDto Summary,
    IReadOnlyList<QuoteDto> Quotes);

public sealed record CreateQuoteCommand(
    Guid CustomerId,
    string Title,
    decimal Amount,
    string? ScopeNote,
    DateOnly? ValidUntil,
    Guid? OwnerUserId);

public sealed record AddQuoteRevisionCommand(
    Guid QuoteId,
    decimal Amount,
    string? ScopeNote);

public sealed record TransitionQuoteStatusCommand(
    Guid QuoteId,
    string TargetStatus,
    string? LossReason);
