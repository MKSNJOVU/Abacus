namespace ABACUSInterfaces.Database_Interfaces;

public interface IDbQuerySession
{
    Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    Task<T> QueryFirstAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    // For value types, pass a nullable type (e.g. long?) to distinguish missing/NULL from 0.
    Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    Task<T> QuerySingleAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    Task<T?> QuerySingleOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    Task<T?> ExecuteScalarAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    Task<int> ExecuteAsync(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    // Inside a transaction, finish enumerating before running another command on the same session.
    IAsyncEnumerable<T> QueryUnbufferedAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> QueryAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryAsync<T>(sql, null, cancellationToken);

    Task<T> QueryFirstAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryFirstAsync<T>(sql, null, cancellationToken);

    Task<T?> QueryFirstOrDefaultAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryFirstOrDefaultAsync<T>(sql, null, cancellationToken);

    Task<T> QuerySingleAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<T>(sql, null, cancellationToken);

    Task<T?> QuerySingleOrDefaultAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<T>(sql, null, cancellationToken);

    Task<T?> ExecuteScalarAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        ExecuteScalarAsync<T>(sql, null, cancellationToken);

    Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken = default) =>
        ExecuteAsync(sql, null, cancellationToken);

    IAsyncEnumerable<T> QueryUnbufferedAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryUnbufferedAsync<T>(sql, null, cancellationToken);
}
