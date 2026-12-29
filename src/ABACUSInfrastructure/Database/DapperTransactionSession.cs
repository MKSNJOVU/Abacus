using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using ABACUSInterfaces.Database;
using Dapper;

namespace ABACUSInfrastructure.Database;

/// <summary>
/// A query session bound to an active <see cref="DbConnection"/> and <see cref="DbTransaction"/>.
/// Marked completed when the owning transaction scope exits so captured references fail fast.
/// </summary>
internal sealed class DapperTransactionSession : IDbQuerySession
{
    private readonly DbConnection _connection;
    private readonly DbTransaction _transaction;
    private readonly int? _defaultCommandTimeoutSeconds;
    private volatile bool _isCompleted;

    internal DapperTransactionSession(
        DbConnection connection,
        DbTransaction transaction,
        int? defaultCommandTimeoutSeconds)
    {
        _connection = connection;
        _transaction = transaction;
        _defaultCommandTimeoutSeconds = defaultCommandTimeoutSeconds;
    }

    public Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.QueryAsync<T>(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public Task<T> QueryFirstAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.QueryFirstAsync<T>(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.QueryFirstOrDefaultAsync<T>(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public Task<T> QuerySingleAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.QuerySingleAsync<T>(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public Task<T?> QuerySingleOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.QuerySingleOrDefaultAsync<T>(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public Task<T?> ExecuteScalarAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.ExecuteScalarAsync<T>(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public Task<int> ExecuteAsync(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        return DapperCommandRunner.ExecuteAsync(
            _connection,
            _transaction,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken);
    }

    public IAsyncEnumerable<T> QueryUnbufferedAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCompleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        return QueryUnbufferedCoreAsync<T>(sql, parameters, cancellationToken);
    }

    internal void MarkCompleted()
    {
        _isCompleted = true;
    }

    private async IAsyncEnumerable<T> QueryUnbufferedCoreAsync<T>(
        string sql,
        object? parameters,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ThrowIfCompleted();

        IAsyncEnumerable<T> stream = _connection.QueryUnbufferedAsync<T>(
            sql,
            parameters,
            _transaction,
            _defaultCommandTimeoutSeconds,
            CommandType.Text);

        await foreach (T row in stream.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            ThrowIfCompleted();
            yield return row;
            ThrowIfCompleted();
        }
    }

    private void ThrowIfCompleted()
    {
        ObjectDisposedException.ThrowIf(_isCompleted, this);
    }
}
