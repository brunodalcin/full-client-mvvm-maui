using developer_evaluation_mvvm_di.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace developer_evaluation_mvvm_di.Tests;

public class PostgreSqlInitializerTests
{
    private const string DefaultPostgreSqlConnectionString = "Host=localhost;Port=5433;Database=clients;Username=postgres;Password=postgres";
    private const string PostgreSqlConnectionStringEnvironmentVariable = "CLIENTS_DB_CONNECTION";

    [Fact]
    [Trait("Category", "Integration")]
    public async Task InitializeAsync_ShouldCreateClientsTable_WhenPostgreSqlIsAvailable()
    {
        var postgreSqlConnectionString = GetPostgreSqlConnectionString();
        var dbContext = new DbContext(new DatabaseOptions
        {
            PostgreSqlConnectionString = postgreSqlConnectionString
        });

        var initializer = new PostgreSqlInitializer(dbContext, NullLogger<PostgreSqlInitializer>.Instance);

        await initializer.InitializeAsync();

        await using var connection = new NpgsqlConnection(postgreSqlConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'clients');",
            connection);

        var exists = (bool)(await command.ExecuteScalarAsync())!;

        Assert.True(exists);
    }

    private static string GetPostgreSqlConnectionString()
    {
        return Environment.GetEnvironmentVariable(PostgreSqlConnectionStringEnvironmentVariable)
            ?? DefaultPostgreSqlConnectionString;
    }
}
