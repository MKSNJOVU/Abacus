using ABACUSInterfaces.Transaction_Interfaces;
using ABACUSModels.Abacus_Enums;
using ABACUSModels.Abacus_Records;

namespace ABACUSLedger.Abacus_Engine;

public class TransactionValidator : ITransactionValidator<JournalTransactionRequest>
{
    #region Constants

    private const long BalancedAmount = 0;

    #endregion

    #region Methods

    public JournalTransactionResult<JournalTransactionRequest> ValidateEntries(JournalTransactionRequest request)
    {
        if (request.Entries is null)
        {
            return new JournalTransactionError($"Journal entries cannot be null for {request.Description}",
                JournalErrors.InvalidRequest);
        }

        if (!HasMultipleEntries(request.Entries))
        {
            return new JournalTransactionError($"Transaction does not contain more than one entry for {request.Description}",
                JournalErrors.InvalidRequest);
        }

        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            return new JournalTransactionError($"Transaction does not contain an idempotency key for {request.Description}",
                JournalErrors.InvalidRequest);
        }

        if (!IsValidPerEntryAmount(request.Entries))
        {
            return new JournalTransactionError($"Transaction entry amounts are invalid for {request.Description}",
                JournalErrors.InvalidRequest);
        }

        foreach (JournalEntry entry in request.Entries)
        {
            if (!IsValidCurrency(entry.Currency))
            {
                return new JournalTransactionError($"Transaction does not use a valid currency {entry.Currency}",
                    JournalErrors.InvalidRequest);
            }
        }

        (long Amount, bool IsBalanced) transactionCheck = IsBalancedTransaction(request.Entries);


        if (!transactionCheck.IsBalanced)
        {
            return new JournalTransactionError(
                $"Transaction does not balance by {transactionCheck.Amount} for {request.Entries.Select(entry => entry.Currency)}",
                JournalErrors.TransactionImbalance,
                transactionCheck.Amount);
        }

        if (transactionCheck.Amount >= long.MaxValue)
            return new JournalTransactionError($"Transaction amount is too large: ${transactionCheck.Amount}",
                JournalErrors.IncalculableAmount,
                transactionCheck.Amount);


        return request;
    }

    #endregion

    #region Private Helpers

    private static bool HasMultipleEntries(IReadOnlyList<JournalEntry>? entries) => entries is { Count: > 1 };

    private static bool IsValidCurrency(string? currency) => currency is { Length: 3 } && currency.All(char.IsAsciiLetterUpper);

    private static bool IsValidPerEntryAmount(IReadOnlyList<JournalEntry> entries) =>
        entries.All(entry => entry.Amount != 0 && entry.Amount < long.MaxValue);

    private static (long Amount, bool IsBalanced) IsBalancedTransaction(IReadOnlyList<JournalEntry> entries)
    {
        foreach (IGrouping<string, JournalEntry> currencyGroup in entries.GroupBy(entry => entry.Currency))
        {
            long currencyBalance = currencyGroup.Sum(entry => entry.Amount);

            if (currencyBalance != BalancedAmount)
            {
                return (currencyBalance, false);
            }
        }

        return (BalancedAmount, true);
    }

    #endregion
}
