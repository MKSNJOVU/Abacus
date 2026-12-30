using ABACUSModels.Abacus_Enums;

namespace ABACUSModels.Abacus_Records;

public record PostedJournalTransaction(
    IReadOnlyList<JournalEntry> Entries,
    long TransactionId,
    string? Description,
    string IdempotencyKey,
    DateTimeOffset CreatedAt);

public record JournalTransactionRequest(string IdempotencyKey, IReadOnlyList<JournalEntry> Entries, string? Description = null);

public record JournalEntry(long AccountId, long Amount, string Currency);

public record JournalTransactionError(string Message, JournalErrors ErrorType, long? Amount = null);

public record JournalTransactionResult
{
    public bool IsSuccess { get; }

    public JournalTransactionError? Error { get; }

    protected JournalTransactionResult(bool isSuccess, JournalTransactionError? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static JournalTransactionResult Success() => new(true, null);


    private static JournalTransactionResult Failure(JournalTransactionError error) =>
        new(false, new JournalTransactionError(error.Message, error.ErrorType, error.Amount));

    public static implicit operator JournalTransactionResult(JournalTransactionError error) => Failure(error);
}

public record JournalTransactionResult<T> : JournalTransactionResult
{
    private JournalTransactionResult(T value) : base(true, null) => Value = value;

    private JournalTransactionResult(JournalTransactionError error) : base(false, error)
    {
    }

    public T? Value { get; }

    public static implicit operator JournalTransactionResult<T>(T value) => new(value);

    public static implicit operator JournalTransactionResult<T>(JournalTransactionError error) => new(error);
}
