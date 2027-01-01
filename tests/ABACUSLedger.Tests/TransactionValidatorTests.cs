using ABACUSLedger.Abacus_Engine;
using ABACUSModels.Abacus_Enums;
using ABACUSModels.Abacus_Records;

namespace ABACUSLedger.Tests;

public sealed class TransactionValidatorTests
{
    private const string ValidIdempotencyKey = "idem-cash-sale-001";

    private readonly TransactionValidator _validator = new();

    [Fact]
    public void PostJournalEntryAsync_WhenCashSaleIsBalanced_ReturnsSuccess()
    {
        JournalTransactionRequest request = new(
            IdempotencyKey: ValidIdempotencyKey,
            Entries: CreateBalancedCashSaleEntries(),
            Description: "Cash sale");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(request, result.Value);
    }

    [Fact]
    public void ValidateEntry_WhenMultiCurrencyTransactionBalancesPerCurrency_ReturnsSuccess()
    {
        IReadOnlyList<JournalEntry> entries =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
            new JournalEntry(AccountId: 2, Amount: -1_000, Currency: "USD"),
            new JournalEntry(AccountId: 3, Amount: 500, Currency: "EUR"),
            new JournalEntry(AccountId: 4, Amount: -500, Currency: "EUR")
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, entries, "Multi-currency sale");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(request, result.Value);
    }

    [Fact]
    public void ValidateEntry_WhenMultiCurrencyTransactionDoesNotBalancePerCurrency_ReturnsFailure()
    {
        IReadOnlyList<JournalEntry> entries =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
            new JournalEntry(AccountId: 2, Amount: -1_000, Currency: "USD"),
            new JournalEntry(AccountId: 3, Amount: 500, Currency: "EUR"),
            new JournalEntry(AccountId: 4, Amount: -510, Currency: "EUR")
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, entries, "EUR is off");
        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        long expected = -10;

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.TransactionImbalance, result.Error.ErrorType);
        Assert.Equal(expected, result.Error.Amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateEntry_WhenIdempotencyKeyIsNullOrWhitespace_ReturnsFailure(
        string? invalidIdempotencyKey)
    {
        JournalTransactionRequest request = new(
            IdempotencyKey: invalidIdempotencyKey!,
            Entries: CreateBalancedCashSaleEntries(),
            Description: "Cash sale");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.InvalidRequest, result.Error.ErrorType);
    }

    [Fact]
    public void ValidateEntry_WhenEntriesIsEmpty_ReturnsFailure()
    {
        JournalTransactionRequest request = new(ValidIdempotencyKey, [], "Empty transaction");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.InvalidRequest, result.Error.ErrorType);
    }

    [Fact]
    public void ValidateEntry_WhenEntriesHasOnlyOneEntry_ReturnsFailure()
    {
        IReadOnlyList<JournalEntry> singleEntry =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD")
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, singleEntry, "Single entry");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.InvalidRequest, result.Error.ErrorType);
        Assert.Contains("more than one entry", result.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateEntry_WhenAnEntryHasZeroAmount_ReturnsFailure()
    {
        IReadOnlyList<JournalEntry> entriesWithZeroAmount =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
            new JournalEntry(AccountId: 2, Amount: -1_000, Currency: "USD"),
            new JournalEntry(AccountId: 3, Amount: 0, Currency: "USD")
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, entriesWithZeroAmount, "Zero amount entry");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.InvalidRequest, result.Error.ErrorType);
        Assert.Contains("amounts are invalid", result.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("usd")]
    [InlineData("US1")]
    [InlineData("US$")]
    public void ValidateEntry_WhenCurrencyCodeIsInvalid_ReturnsFailure(string? invalidCurrency)
    {
        IReadOnlyList<JournalEntry> entries =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: invalidCurrency!),
            new JournalEntry(AccountId: 2, Amount: -1_000, Currency: invalidCurrency!)
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, entries, "Invalid currency");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.InvalidRequest, result.Error.ErrorType);
    }

    [Fact]
    public void ValidateEntry_WhenEntriesDoNotBalance_ReturnsTransactionImbalance()
    {
        IReadOnlyList<JournalEntry> unbalancedEntries =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
            new JournalEntry(AccountId: 2, Amount: -750, Currency: "USD")
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, unbalancedEntries, "Unbalanced sale");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.TransactionImbalance, result.Error.ErrorType);
        Assert.Equal(250L, result.Error.Amount);
    }

    [Fact]
    public void ValidateEntry_WhenOverallSumIsZeroButCurrenciesDoNotBalance_ReturnsTransactionImbalance()
    {
        // Combined sum is 0, but USD (+1000) and EUR (-1000) must each balance independently.
        IReadOnlyList<JournalEntry> crossCurrencyEntries =
        [
            new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
            new JournalEntry(AccountId: 2, Amount: -1_000, Currency: "EUR")
        ];
        JournalTransactionRequest request = new(ValidIdempotencyKey, crossCurrencyEntries, "Cross-currency mismatch");

        JournalTransactionResult<JournalTransactionRequest> result = _validator.ValidateEntries(request);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(JournalErrors.TransactionImbalance, result.Error.ErrorType);
        Assert.Equal(1_000L, result.Error.Amount);
    }

    private static IReadOnlyList<JournalEntry> CreateBalancedCashSaleEntries() =>
    [
        new JournalEntry(AccountId: 1, Amount: 1_000, Currency: "USD"),
        new JournalEntry(AccountId: 2, Amount: -1_000, Currency: "USD")
    ];
}
