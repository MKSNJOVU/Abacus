using ABACUSInfrastructure.Database_Execution;
using Npgsql;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connectionString = builder.Configuration.GetConnectionString("Abacus")
                          ?? throw new InvalidOperationException("Connection string 'Abacus' is not configured.");

builder.Services.AddAbacusDatabase(connectionString);

WebApplication app = builder.Build();

static async Task<string> GetCurrentUserAsync(NpgsqlDataSource dataSource)
{
    await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync();
    await using NpgsqlCommand command = connection.CreateCommand();
    command.CommandText = "SELECT current_user";

    object? result = await command.ExecuteScalarAsync();
    return result?.ToString() ?? string.Empty;
}

app.MapGet("/",
    async (NpgsqlDataSource dataSource) =>
    {
        string currentUser = await GetCurrentUserAsync(dataSource);
        return $"Current user: {currentUser}";
    });

app.Run();
