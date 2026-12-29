using ABACUSInterfaces.Transaction_Interfaces;
using ABACUSModels;
using Npgsql;
using Dapper;

namespace ABACUSInfrastructure;

public class AbacusTransactionGenerator : ITransactionGenerator
{
    #region Private Fields

    private readonly NpgsqlDataSource _dataSource;

    #endregion

    public AbacusTransactionGenerator(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public Task<IReadOnlyList<T>> GenerateTransactionAsync<T>() => throw new NotImplementedException();
}
