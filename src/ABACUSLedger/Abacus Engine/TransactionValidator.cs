using ABACUSInterfaces.Transaction_Interfaces;
using ABACUSModels.Abacus_Enums;
using ABACUSModels.Abacus_Records;

namespace ABACUSLedger.Abacus_Engine;

public class TransactionValidator : ITransactionValidator<JournalTransactions>
{
    #region Constants

    private const long BalancedAmount = 0;

    #endregion

    #region Methods

    public Task<JournalTransactionResult<JournalTransactions>> PostJournalEntryAsync(IReadOnlyList<JournalEntry> entries)
    {
        return Task.FromResult(ValidateEntries(entries));
    }

    #endregion

    #region Private Helpers

    private JournalTransactionResult<JournalTransactions> ValidateEntries(IReadOnlyList<JournalEntry> entries)
    {
        (long Amount, bool IsBalanced) transactionCheck = IsBalancedTransaction(entries);

        if (!transactionCheck.IsBalanced)
        {
            return new JournalTransactionError($"Transaction does not balance by {transactionCheck.Amount}",
                JournalErrors.TransactionImbalance,
                transactionCheck.Amount);
        }

        long transactionId = 1235469; // [TO DO]: connect to the db to get the transaction id on creation.

        return new JournalTransactions(Transactions: entries,
            IdempotencyKey: Guid.CreateVersion7().ToString(),
            TransactionId: transactionId,
            Description: string.Empty);
    }

    private (long Amount, bool IsBalanced) IsBalancedTransaction(IReadOnlyList<JournalEntry> entries)
    {
        long balance = 0;

        if (entries.Count == 0)
        {
            return (balance, false);
        }

        foreach (JournalEntry entry in entries)
        {
            if (entry.Amount < 0)
            {
                balance -= entry.Amount;
            }
            else
            {
                balance += entry.Amount;
            }
        }

        return (balance, balance == BalancedAmount);
    }

    #endregion
}
