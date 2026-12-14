namespace ABACUSModels.Abacus_Records;

public record BankStatementData
{
    public required string? VendorName { get; init; }
    public required string? AccountNumber { get; init; }
    public  long Balance { get; init; }
    public required long Debit { get; init; }
    public required long Credit { get; init; }
    public required string TransactionType { get; init; }
    public  DateTime TransactionDate { get; init; }
}

public sealed record StatementLine
{
    public required string TransactionId { get; init; }
    public required DateOnly BookingDate { get; init; }
    public required long AmountMinor { get; init; }
    public required string Currency { get; init; }
    public required string Description { get; init; }
}
