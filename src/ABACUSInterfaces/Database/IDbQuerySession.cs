namespace ABACUSInterfaces.Database;

/// <summary>
/// Executes parameterized SQL queries and commands against the database without exposing
/// connection lifecycle, pooling, or transaction plumbing to callers.
/// </summary>
/// <remarks>
/// Services that only need to run SQL statements should accept <see cref="IDbQuerySession"/> so they work
/// identically both standalone (against <see cref="IDbQueryExecutor"/>) and inside an atomic transaction scope.
/// </remarks>
public interface IDbQuerySession
{
    /// <summary>
    /// Executes a query and buffers all resulting rows into a read-only list.
    /// </summary>
    Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query and returns the first row, throwing if the result set is empty.
    /// </summary>
    Task<T> QueryFirstAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query and returns the first row, or the default value of <typeparamref name="T"/> if no rows are returned.
    /// </summary>
    /// <remarks>
    /// For value types such as <see cref="long"/>, pass a nullable type argument (for example <c>long?</c>)
    /// to distinguish "no row found" (<see langword="null"/>) from a zero value (<c>0</c>).
    /// </remarks>
    Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query expecting exactly one row, throwing if zero or more than one row is returned.
    /// </summary>
    Task<T> QuerySingleAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query expecting at most one row, returning the default value of <typeparamref name="T"/>
    /// if no rows are returned and throwing if more than one row is returned.
    /// </summary>
    /// <remarks>
    /// For value types such as <see cref="long"/>, pass a nullable type argument (for example <c>long?</c>)
    /// to distinguish "no row found" (<see langword="null"/>) from a zero value (<c>0</c>).
    /// </remarks>
    Task<T?> QuerySingleOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query and returns the first column of the first row, or the default value of
    /// <typeparamref name="T"/> if the result set is empty or the value is SQL <c>NULL</c>.
    /// </summary>
    /// <remarks>
    /// For value types such as <see cref="long"/>, pass a nullable type argument (for example <c>long?</c>)
    /// when a missing row or SQL <c>NULL</c> must be distinguished from <c>0</c>.
    /// </remarks>
    Task<T?> ExecuteScalarAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a parameterized SQL command (or a batched collection of parameter objects) and returns
    /// the number of affected rows.
    /// </summary>
    Task<int> ExecuteAsync(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Streams query results asynchronously without buffering the full result set in memory.
    /// </summary>
    /// <remarks>
    /// When called inside an active PostgreSQL transaction, finish enumerating the stream before issuing
    /// another command on the same <see cref="IDbQuerySession"/> (PostgreSQL allows only one active command
    /// per connection at a time).
    /// </remarks>
    IAsyncEnumerable<T> QueryUnbufferedAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a parameterless query and buffers all resulting rows into a read-only list.
    /// </summary>
    Task<IReadOnlyList<T>> QueryAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryAsync<T>(sql, null, cancellationToken);

    /// <summary>
    /// Executes a parameterless query and returns the first row, throwing if the result set is empty.
    /// </summary>
    Task<T> QueryFirstAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryFirstAsync<T>(sql, null, cancellationToken);

    /// <summary>
    /// Executes a parameterless query and returns the first row, or the default value of <typeparamref name="T"/> if empty.
    /// </summary>
    Task<T?> QueryFirstOrDefaultAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryFirstOrDefaultAsync<T>(sql, null, cancellationToken);

    /// <summary>
    /// Executes a parameterless query expecting exactly one row.
    /// </summary>
    Task<T> QuerySingleAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<T>(sql, null, cancellationToken);

    /// <summary>
    /// Executes a parameterless query expecting at most one row.
    /// </summary>
    Task<T?> QuerySingleOrDefaultAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<T>(sql, null, cancellationToken);

    /// <summary>
    /// Executes a parameterless query and returns the first column of the first row.
    /// </summary>
    Task<T?> ExecuteScalarAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        ExecuteScalarAsync<T>(sql, null, cancellationToken);

    /// <summary>
    /// Executes a parameterless SQL command and returns the number of affected rows.
    /// </summary>
    Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken = default) =>
        ExecuteAsync(sql, null, cancellationToken);

    /// <summary>
    /// Streams results of a parameterless query asynchronously without buffering the full result set in memory.
    /// </summary>
    IAsyncEnumerable<T> QueryUnbufferedAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryUnbufferedAsync<T>(sql, null, cancellationToken);
}
