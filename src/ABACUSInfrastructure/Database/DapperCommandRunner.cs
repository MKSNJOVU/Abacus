using System.Data;
using System.Data.Common;
using Dapper;

namespace ABACUSInfrastructure.Database;

/// <summary>
/// Centralizes Dapper <see cref="CommandDefinition"/> construction and result materialization
/// so standalone and transactional execution share identical cancellation, timeout, and validation behavior.
/// </summary>
internal static class DapperCommandRunner
{
    internal static async Task<IReadOnlyList<T>> QueryAsync<T>(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        IEnumerable<T> rows = await connection.QueryAsync<T>(command).ConfigureAwait(false);
        return rows as IReadOnlyList<T> ?? rows.ToList();
    }

    internal static Task<T> QueryFirstAsync<T>(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        return connection.QueryFirstAsync<T>(command);
    }

    internal static Task<T?> QueryFirstOrDefaultAsync<T>(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        return connection.QueryFirstOrDefaultAsync<T>(command);
    }

    internal static Task<T> QuerySingleAsync<T>(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        return connection.QuerySingleAsync<T>(command);
    }

    internal static Task<T?> QuerySingleOrDefaultAsync<T>(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        return connection.QuerySingleOrDefaultAsync<T>(command);
    }

    internal static Task<T?> ExecuteScalarAsync<T>(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        return connection.ExecuteScalarAsync<T>(command);
    }

    internal static Task<int> ExecuteAsync(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        object? parameters,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        CommandDefinition command = CreateCommand(sql, parameters, transaction, commandTimeoutSeconds, cancellationToken);
        return connection.ExecuteAsync(command);
    }

    private static CommandDefinition CreateCommand(
        string sql,
        object? parameters,
        DbTransaction? transaction,
        int? commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        return new CommandDefinition(
            commandText: sql,
            parameters: parameters,
            transaction: transaction,
            commandTimeout: commandTimeoutSeconds,
            commandType: CommandType.Text,
            flags: CommandFlags.Buffered,
            cancellationToken: cancellationToken);
    }
}
