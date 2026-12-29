using System.Data.Common;
using ABACUSInterfaces.Database;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ABACUSInfrastructure.Database;

/// <summary>
/// Dependency injection registration helpers for the PostgreSQL + Dapper query executor.
/// </summary>
public static class DatabaseServiceCollectionExtensions
{
    /// <summary>
    /// Registers an <see cref="NpgsqlDataSource"/> together with <see cref="IDbQueryExecutor"/> and
    /// <see cref="IDbQuerySession"/> as singletons for the given PostgreSQL connection string.
    /// </summary>
    public static IServiceCollection AddAbacusDatabase(
        this IServiceCollection services,
        string connectionString,
        Action<NpgsqlDataSourceBuilder>? configureDataSource = null,
        int? defaultCommandTimeoutSeconds = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ValidateCommandTimeout(defaultCommandTimeoutSeconds);

        if (configureDataSource is null)
        {
            services.AddNpgsqlDataSource(connectionString);
        }
        else
        {
            services.AddNpgsqlDataSource(connectionString, configureDataSource);
        }

        services.TryAddSingleton<IDbQueryExecutor>((IServiceProvider serviceProvider) =>
            new DapperQueryExecutor(
                serviceProvider.GetRequiredService<DbDataSource>(),
                serviceProvider.GetService<ILogger<DapperQueryExecutor>>(),
                defaultCommandTimeoutSeconds));

        services.TryAddSingleton<IDbQuerySession>((IServiceProvider serviceProvider) =>
            serviceProvider.GetRequiredService<IDbQueryExecutor>());

        return services;
    }

    /// <summary>
    /// Registers a keyed <see cref="NpgsqlDataSource"/> together with keyed <see cref="IDbQueryExecutor"/> and
    /// <see cref="IDbQuerySession"/> singletons (for example, a separate read-only PostgreSQL role or secondary database).
    /// </summary>
    public static IServiceCollection AddKeyedAbacusDatabase(
        this IServiceCollection services,
        object serviceKey,
        string connectionString,
        Action<NpgsqlDataSourceBuilder>? configureDataSource = null,
        int? defaultCommandTimeoutSeconds = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serviceKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ValidateCommandTimeout(defaultCommandTimeoutSeconds);

        if (configureDataSource is null)
        {
            services.AddNpgsqlDataSource(connectionString, serviceKey: serviceKey);
        }
        else
        {
            services.AddNpgsqlDataSource(connectionString, configureDataSource, serviceKey: serviceKey);
        }

        services.TryAddKeyedSingleton<IDbQueryExecutor>(
            serviceKey,
            (IServiceProvider serviceProvider, object? key) =>
                new DapperQueryExecutor(
                    serviceProvider.GetRequiredKeyedService<DbDataSource>(key),
                    serviceProvider.GetService<ILogger<DapperQueryExecutor>>(),
                    defaultCommandTimeoutSeconds));

        services.TryAddKeyedSingleton<IDbQuerySession>(
            serviceKey,
            (IServiceProvider serviceProvider, object? key) =>
                serviceProvider.GetRequiredKeyedService<IDbQueryExecutor>(key));

        return services;
    }

    private static void ValidateCommandTimeout(int? defaultCommandTimeoutSeconds)
    {
        if (defaultCommandTimeoutSeconds is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultCommandTimeoutSeconds),
                defaultCommandTimeoutSeconds,
                "Default command timeout must be greater than zero seconds.");
        }
    }
}
