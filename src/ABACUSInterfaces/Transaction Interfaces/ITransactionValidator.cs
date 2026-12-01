using ABACUSModels.Abacus_Records;

namespace ABACUSInterfaces.Transaction_Interfaces;

public interface ITransactionValidator<T> where T : class
{
    Task<JournalTransactionResult<T>> PostJournalEntryAsync(IReadOnlyList<JournalEntry> entries);
}
