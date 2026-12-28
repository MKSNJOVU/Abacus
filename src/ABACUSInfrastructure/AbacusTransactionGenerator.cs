using ABACUSInterfaces.Transaction_Interfaces;
using ABACUSModels;

namespace ABACUSInfrastructure;

public class AbacusTransactionGenerator : ITransactionGenerator
{
    public Task<IReadOnlyList<T>> GenerateTransactionAsync<T>() => throw new NotImplementedException();
}
