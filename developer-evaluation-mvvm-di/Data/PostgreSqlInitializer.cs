using Dapper;
using Microsoft.Extensions.Logging;

namespace developer_evaluation_mvvm_di.Data
{
    public class PostgreSqlInitializer : IPostgreSqlInitializer
    {
        private const string CreateClientsTableSql = """
            CREATE TABLE IF NOT EXISTS clients (
                id SERIAL PRIMARY KEY,
                name TEXT NOT NULL,
                lastname TEXT NOT NULL,
                age INT NOT NULL,
                address TEXT NOT NULL
            );
            """;

        private readonly DbContext dbContext;
        private readonly ILogger<PostgreSqlInitializer> logger;

        public PostgreSqlInitializer(DbContext dbContext, ILogger<PostgreSqlInitializer> logger)
        {
            this.dbContext = dbContext;
            this.logger = logger;
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await using var connection = dbContext.CreatePostgreSqlConnection();
                await connection.OpenAsync(cancellationToken);
                await connection.ExecuteAsync(new CommandDefinition(CreateClientsTableSql, cancellationToken: cancellationToken));
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "PostgreSQL initialization skipped. Database-backed features may not work until PostgreSQL is available.");
            }
        }
    }
}
