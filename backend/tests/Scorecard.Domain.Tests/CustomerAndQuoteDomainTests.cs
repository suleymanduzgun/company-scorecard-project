using Scorecard.Domain.Common;
using Scorecard.Domain.Customers;
using Scorecard.Domain.Quotes;
using Xunit;

namespace Scorecard.Domain.Tests;

public sealed class CustomerAndQuoteDomainTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void Customer_Create_RejectsBlankName(string badName)
    {
        var result = Customer.Create(Guid.CreateVersion7(), badName, null, null, FixedNow);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCode.Validation, result.Error!.Code);
    }

    [Fact]
    public void Quote_AddRevision_AppendsVersionAndBlocksClosedQuotes()
    {
        var quote = CreateSampleQuote();
        Assert.Single(quote.Revisions);
        Assert.Equal(0, quote.LatestRevision.RevisionNumber);
        Assert.Equal(450000m, quote.LatestRevision.Amount);

        var r1 = quote.AddRevision(420000m, "Saha eğitimi çıktı", FixedNow.AddDays(3));
        Assert.True(r1.IsSuccess);
        Assert.Equal(1, r1.Value!.RevisionNumber);
        Assert.Equal(QuoteStatus.InRevision, quote.Status);
        Assert.Equal(2, quote.Revisions.Count);
        Assert.Equal(420000m, quote.LatestRevision.Amount);

        Assert.True(quote.TransitionStatus(QuoteStatus.Won, null, FixedNow.AddDays(5)).IsSuccess);

        var blocked = quote.AddRevision(400000m, "Geç revizyon", FixedNow.AddDays(6));
        Assert.False(blocked.IsSuccess);
        Assert.Equal(ErrorCode.Conflict, blocked.Error!.Code);
        Assert.Equal(2, quote.Revisions.Count);
    }

    [Fact]
    public void Quote_StatusTransitions_EnforceLifecycleAndBlockClosed()
    {
        var quote = CreateSampleQuote();

        var directWinFromDraft = quote.TransitionStatus(QuoteStatus.Won, null, FixedNow);
        Assert.False(directWinFromDraft.IsSuccess);
        Assert.Equal(ErrorCode.Conflict, directWinFromDraft.Error!.Code);

        Assert.True(quote.TransitionStatus(QuoteStatus.Sent, null, FixedNow.AddDays(1)).IsSuccess);
        Assert.True(quote.TransitionStatus(QuoteStatus.Won, null, FixedNow.AddDays(2)).IsSuccess);

        var reopen = quote.TransitionStatus(QuoteStatus.Sent, null, FixedNow.AddDays(3));
        Assert.False(reopen.IsSuccess);
        Assert.Equal(ErrorCode.Conflict, reopen.Error!.Code);
    }

    [Fact]
    public void Quote_MarkLost_RequiresLossReason()
    {
        var quote = CreateSampleQuote();
        Assert.True(quote.TransitionStatus(QuoteStatus.Sent, null, FixedNow).IsSuccess);

        var withoutReason = quote.TransitionStatus(QuoteStatus.Lost, null, FixedNow.AddDays(1));
        Assert.False(withoutReason.IsSuccess);
        Assert.Equal(ErrorCode.Validation, withoutReason.Error!.Code);

        var withReason = quote.TransitionStatus(QuoteStatus.Lost, LossReason.Price, FixedNow.AddDays(1));
        Assert.True(withReason.IsSuccess);
        Assert.Equal(QuoteStatus.Lost, quote.Status);
        Assert.Equal(LossReason.Price, quote.LossReason);
    }

    [Fact]
    public void QuoteRevision_Create_RejectsSubCentZeroAndOversizedNote()
    {
        var subCent = QuoteRevision.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), 0, 0.004m, "Not", FixedNow);
        Assert.False(subCent.IsSuccess);
        Assert.Equal(ErrorCode.Validation, subCent.Error!.Code);

        var longNote = new string('x', 1001);
        var oversized = QuoteRevision.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), 0, 100m, longNote, FixedNow);
        Assert.False(oversized.IsSuccess);
        Assert.Equal(ErrorCode.Validation, oversized.Error!.Code);
    }

    private static Quote CreateSampleQuote() =>
        Quote.Create(
            Guid.CreateVersion7(),
            "TKF-2026-001",
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Depo Otomasyon Sistemi",
            450000m,
            "İlk teklif",
            new DateOnly(2027, 1, 31),
            FixedNow).Value!;
}
