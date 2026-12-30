using ABACUSLedger.Abacus_Engine;
using ABACUSModels.Abacus_Enums;
using ABACUSModels.Abacus_Records;

namespace ABACUSLedger.Tests;

public sealed class TransactionValidatorTests
{
    private readonly TransactionValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PostJournalEntryAsync_WhenIdempotencyKeyIsNullOrWhitespace_ReturnsFailure(
        string? invalidIdempotencyKey)
    {
        // Arrange: keep everything else valid (balanced 10.00 USD sale) so we isolate the idempotency key rule.
        IReadOnlyList<JournalEntry> validEntries =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
            new JournalEntry(AccountId: 2, Amount: -1_000, Currency: "USD")
        ];

        JournalTransactionRequest request = new(
            IdempotencyKey: invalidIdempotencyKey!,
            Entries: validEntries,
            Description: "Cash sale");

        // Act
        JournalTransactionResult<JournalTransactionRequest> result = await _validator.PostJournalEntryAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.UnauthorisedTransaction, result.Error.ErrorType);
        Assert.Contains("idempotency key", result.Error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
