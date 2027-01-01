using ABACUSModels.Abacus_Records;

namespace ABACUSInterfaces.Transaction_Interfaces;

public interface ITransactionValidator<T> where T : class
{
    JournalTransactionResult<T> ValidateEntries(JournalTransactionRequest request);
}
