using developer_evaluation_mvvm_di.Data;
using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace developer_evaluation_mvvm_di.Tests;

public class ClientServicePostgreSqlTests
{
    private const string DefaultPostgreSqlConnectionString = "Host=localhost;Port=5433;Database=clients;Username=postgres;Password=postgres";
    private const string PostgreSqlConnectionStringEnvironmentVariable = "CLIENTS_DB_CONNECTION";

    [Fact]
    [Trait("Category", "Integration")]
    public async Task ClientService_ShouldRunCrudAgainstPostgreSql()
    {
        var postgreSqlConnectionString = GetPostgreSqlConnectionString();
        var dbContext = new DbContext(new DatabaseOptions
        {
            PostgreSqlConnectionString = postgreSqlConnectionString
        });

        var initializer = new PostgreSqlInitializer(dbContext, NullLogger<PostgreSqlInitializer>.Instance);
        await initializer.InitializeAsync();

        var clientService = new ClientService(dbContext, initializer);
        var client = new Client
        {
            Name = "Integration",
            LastName = "Test",
            Age = 24,
            Address = "A Street"
        };

        try
        {
            await clientService.Create(client);

            Assert.True(client.ID > 0);

            var createdClient = await clientService.GetByIdAsync(client.ID);

            Assert.NotNull(createdClient);
            Assert.Equal("Integration", createdClient.Name);

            client.Address = "Updated Street";
            await clientService.Update(client);

            var updatedClient = await clientService.GetByIdAsync(client.ID);

            Assert.NotNull(updatedClient);
            Assert.Equal("Updated Street", updatedClient.Address);

            await clientService.Delete(client.ID);

            var deletedClient = await clientService.GetByIdAsync(client.ID);

            Assert.Null(deletedClient);
        }
        finally
        {
            if (client.ID > 0)
                await clientService.Delete(client.ID);
        }
    }

    private static string GetPostgreSqlConnectionString()
    {
        return Environment.GetEnvironmentVariable(PostgreSqlConnectionStringEnvironmentVariable)
            ?? DefaultPostgreSqlConnectionString;
    }
}
