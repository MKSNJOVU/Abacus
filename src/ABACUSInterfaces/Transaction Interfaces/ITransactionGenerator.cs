namespace ABACUSInterfaces.Transaction_Interfaces;

public interface ITransactionGenerator
{
    Task<IReadOnlyList<T>> GenerateTransactionAsync<T>();
}
