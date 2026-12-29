using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using ABACUSInterfaces.Database;
using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ABACUSInfrastructure.Database;

/// <summary>
/// Dapper-backed <see cref="IDbQueryExecutor"/> built on <see cref="DbDataSource"/> (such as <see cref="Npgsql.NpgsqlDataSource"/>).
/// </summary>
/// <remarks>
/// <para>
/// This service is thread-safe, holds no per-request mutable state, and is intended to be registered as a singleton.
/// It does not dispose the injected <see cref="DbDataSource"/>; the caller or DI container owns the data source lifetime.
/// </para>
/// <para>
/// Switching between test, development, production, or read-only databases requires only supplying a different
/// <see cref="DbDataSource"/> (or connection string during DI registration).
/// </para>
/// </remarks>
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
        // PostgreSQL columns use snake_case (e.g., account_id, idempotency_key) while C# records use PascalCase.
        // Note: Dapper caches type maps on first query, so configuring this once here ensures consistency
        // both under DI and when instantiated directly in integration tests.
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <summary>
    /// Creates a new <see cref="DapperQueryExecutor"/> backed by the given <paramref name="dataSource"/>.
    /// </summary>
    /// <param name="dataSource">The pooled data source (for example <see cref="Npgsql.NpgsqlDataSource"/>).</param>
    /// <param name="logger">Optional logger for operational diagnostics such as rollback failures.</param>
    /// <param name="defaultCommandTimeoutSeconds">
    /// Optional per-command timeout in seconds. When <see langword="null"/>, the data source's default timeout applies.
    /// </param>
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
        // When a deferred PostgreSQL constraint trigger fails during CommitAsync, PostgreSQL has already
        // aborted the transaction and Npgsql clears transaction.Connection. Never mask the original exception.
        if (transaction.Connection is null)
        {
            return;
        }

        try
        {
            // Always pass CancellationToken.None so a caller-cancelled operation still rolls back cleanly
            // before returning the connection to the pool.
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception rollbackException)
        {
            _logRollbackFailed(_logger, rollbackException);
        }
    }
}
