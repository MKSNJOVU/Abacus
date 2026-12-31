using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using ABACUSInterfaces.Database_Interfaces;
using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ABACUSInfrastructure.Database_Execution;

public sealed class DapperQueryExecutor : IDbQueryExecutor
{
    private static readonly Action<ILogger, Exception?> _logRollbackFailed =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1001, nameof(TryRollbackAsync)),
            "Database transaction rollback failed after an operation or commit error. Rethrowing the original exception.");

    private readonly DbDataSource _dataSource;
    private readonly ILogger<DapperQueryExecutor> _logger;
    private readonly int? _defaultCommandTimeoutSeconds;

    static DapperQueryExecutor()
    {
        // Maps PostgreSQL snake_case columns to PascalCase C# members; must run before the first query.
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    public DapperQueryExecutor(
        DbDataSource dataSource,
        ILogger<DapperQueryExecutor>? logger = null,
        int? defaultCommandTimeoutSeconds = null)
    {
        ArgumentNullException.ThrowIfNull(dataSource);

        if (defaultCommandTimeoutSeconds is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultCommandTimeoutSeconds),
                defaultCommandTimeoutSeconds,
                "Default command timeout must be greater than zero seconds.");
        }

        _dataSource = dataSource;
        _logger = logger ?? NullLogger<DapperQueryExecutor>.Instance;
        _defaultCommandTimeoutSeconds = defaultCommandTimeoutSeconds;
    }

    public async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.QueryAsync<T>(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryAsync<T>(sql, null, cancellationToken);

    public async Task<T> QueryFirstAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.QueryFirstAsync<T>(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<T> QueryFirstAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryFirstAsync<T>(sql, null, cancellationToken);

    public async Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.QueryFirstOrDefaultAsync<T>(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<T?> QueryFirstOrDefaultAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryFirstOrDefaultAsync<T>(sql, null, cancellationToken);

    public async Task<T> QuerySingleAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.QuerySingleAsync<T>(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<T> QuerySingleAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<T>(sql, null, cancellationToken);

    public async Task<T?> QuerySingleOrDefaultAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.QuerySingleOrDefaultAsync<T>(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<T>(sql, null, cancellationToken);

    public async Task<T?> ExecuteScalarAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.ExecuteScalarAsync<T>(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<T?> ExecuteScalarAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        ExecuteScalarAsync<T>(sql, null, cancellationToken);

    public async Task<int> ExecuteAsync(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await DapperCommandRunner.ExecuteAsync(
            connection,
            null,
            sql,
            parameters,
            _defaultCommandTimeoutSeconds,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken = default) =>
        ExecuteAsync(sql, null, cancellationToken);

    public IAsyncEnumerable<T> QueryUnbufferedAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        return QueryUnbufferedCoreAsync<T>(sql, parameters, cancellationToken);
    }

    public IAsyncEnumerable<T> QueryUnbufferedAsync<T>(string sql, CancellationToken cancellationToken = default) =>
        QueryUnbufferedAsync<T>(sql, null, cancellationToken);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDbQuerySession, CancellationToken, Task<TResult>> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using DbTransaction transaction = await connection
            .BeginTransactionAsync(isolationLevel, cancellationToken)
            .ConfigureAwait(false);

        DapperTransactionSession session = new(connection, transaction, _defaultCommandTimeoutSeconds);

        try
        {
            TResult result;
            try
            {
                result = await operation(session, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                session.MarkCompleted();
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (Exception)
        {
            await TryRollbackAsync(transaction).ConfigureAwait(false);
            throw;
        }
    }

    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDbQuerySession, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted, cancellationToken);

    public Task ExecuteInTransactionAsync(
        Func<IDbQuerySession, CancellationToken, Task> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return ExecuteInTransactionAsync(
            async (IDbQuerySession session, CancellationToken ct) =>
            {
                await operation(session, ct).ConfigureAwait(false);
                return true;
            },
            isolationLevel,
            cancellationToken);
    }

    public Task ExecuteInTransactionAsync(
        Func<IDbQuerySession, CancellationToken, Task> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, IsolationLevel.ReadCommitted, cancellationToken);

    private async IAsyncEnumerable<T> QueryUnbufferedCoreAsync<T>(
        string sql,
        object? parameters,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using DbConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        IAsyncEnumerable<T> stream = connection.QueryUnbufferedAsync<T>(
            sql,
            parameters,
            null,
            _defaultCommandTimeoutSeconds,
            CommandType.Text);

        await foreach (T row in stream.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            yield return row;
        }
    }

    private async Task TryRollbackAsync(DbTransaction transaction)
    {
        // Deferred PostgreSQL trigger failures abort on commit and clear Connection; keep the original error.
        if (transaction.Connection is null)
        {
            return;
        }

        try
        {
            // Ignore caller cancellation so rollback still cleans up the pooled connection.
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception rollbackException)
        {
            _logRollbackFailed(_logger, rollbackException);
        }
    }
}
