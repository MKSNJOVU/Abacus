using System.Data;

namespace ABACUSInterfaces.Database;

/// <summary>
/// Top-level database query executor for application and ledger services.
/// </summary>
/// <remarks>
/// Single-statement calls execute on a pooled connection managed automatically by the executor.
/// Multi-statement atomic work (such as posting a ledger transaction and its entries) runs through
/// <c>ExecuteInTransactionAsync</c>, which commits on success and rolls back automatically if the delegate or commit fails.
/// </remarks>
public interface IDbQueryExecutor : IDbQuerySession
{
    /// <summary>
    /// Executes <paramref name="operation"/> inside a single database transaction at the specified
    /// <paramref name="isolationLevel"/>, committing when the delegate succeeds and rolling back on any failure.
    /// </summary>
    /// <remarks>
    /// The <see cref="IDbQuerySession"/> passed to <paramref name="operation"/> is valid only for the duration
    /// of the callback and must not be captured or used after the transaction completes.
    /// </remarks>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDbQuerySession, CancellationToken, Task<TResult>> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes <paramref name="operation"/> inside a single database transaction at the specified
    /// <paramref name="isolationLevel"/>, committing when the delegate succeeds and rolling back on any failure.
    /// </summary>
    /// <remarks>
    /// The <see cref="IDbQuerySession"/> passed to <paramref name="operation"/> is valid only for the duration
    /// of the callback and must not be captured or used after the transaction completes.
    /// </remarks>
    Task ExecuteInTransactionAsync(
        Func<IDbQuerySession, CancellationToken, Task> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes <paramref name="operation"/> inside a single database transaction using
    /// <see cref="IsolationLevel.ReadCommitted"/> (PostgreSQL's default isolation level).
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDbQuerySession, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted, cancellationToken);

    /// <summary>
    /// Executes <paramref name="operation"/> inside a single database transaction using
    /// <see cref="IsolationLevel.ReadCommitted"/> (PostgreSQL's default isolation level).
    /// </summary>
    Task ExecuteInTransactionAsync(
        Func<IDbQuerySession, CancellationToken, Task> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted, cancellationToken);
}
