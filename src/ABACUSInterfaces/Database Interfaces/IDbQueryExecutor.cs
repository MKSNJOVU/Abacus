using System.Data;

namespace ABACUSInterfaces.Database_Interfaces;

public interface IDbQueryExecutor : IDbQuerySession
{
    // Commits on return and rolls back on failure; do not capture the session beyond the callback.
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDbQuerySession, CancellationToken, Task<TResult>> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<IDbQuerySession, CancellationToken, Task> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default);

    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDbQuerySession, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted, cancellationToken);

    Task ExecuteInTransactionAsync(
        Func<IDbQuerySession, CancellationToken, Task> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted, cancellationToken);
}
