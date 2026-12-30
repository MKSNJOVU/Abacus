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

    public Task<JournalTransactionResult<JournalTransactionRequest>> PostJournalEntryAsync(JournalTransactionRequest entries)
    {
        return Task.FromResult(ValidateEntries(entries));
    }

    #endregion

    #region Private Helpers

    private JournalTransactionResult<JournalTransactionRequest> ValidateEntries(JournalTransactionRequest request)
    {
        if (!HasMultipleEntries(request.Entries))
        {
            return new JournalTransactionError($"Transaction does not contain more than one entry for {request.Description}",
                JournalErrors.UnauthorisedTransaction);
        }

        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            return new JournalTransactionError($"Transaction does not contain an idempotency key for {request.Description}",
                JournalErrors.UnauthorisedTransaction);
        }

        if (!IsValidPerEntryAmount(request.Entries))
        {
            return new JournalTransactionError($"Transaction entry amounts are invalid for {request.Description}",
                JournalErrors.UnauthorisedTransaction);
        }

        foreach (JournalEntry entry in request.Entries)
        {
            if (!IsValidCurrency(entry.Currency))
            {
                return new JournalTransactionError($"Transaction does not use a valid currency {entry.Currency}",
                    JournalErrors.UnauthorisedTransaction);
            }
        }

        (long Amount, bool IsBalanced) transactionCheck = IsBalancedTransaction(request.Entries);

        if (!transactionCheck.IsBalanced)
        {
            return new JournalTransactionError($"Transaction does not balance by {transactionCheck.Amount}",
                JournalErrors.TransactionImbalance,
                transactionCheck.Amount);
        }

        return request;
    }

    private static bool HasMultipleEntries(IReadOnlyList<JournalEntry>? entries) => entries is { Count: > 1 };

    private static bool IsValidCurrency(string? currency) => currency is { Length: 3 } && currency.All(char.IsAsciiLetterUpper);

    private static bool IsValidPerEntryAmount(IReadOnlyList<JournalEntry> entries) => entries.All(entry => entry.Amount != 0);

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
