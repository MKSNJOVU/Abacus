using ABACUSInterfaces.Transaction_Interfaces;

namespace ABACUSLedger.Abacus_Engine;

public class TransactionGenerator : ITransactionGenerator
{
    public Task<IReadOnlyList<T>> GenerateTransactionAsync<T>()
    {
        throw new NotImplementedException();
    }
}
