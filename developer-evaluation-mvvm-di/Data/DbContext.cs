using Npgsql;

namespace developer_evaluation_mvvm_di.Data
{
    public class DbContext
    {
        public string PostgreSqlConnectionString { get; }

        public DbContext(DatabaseOptions databaseOptions)
        {
            PostgreSqlConnectionString = databaseOptions.PostgreSqlConnectionString;
        }

        public NpgsqlConnection CreatePostgreSqlConnection()
        {
            return new NpgsqlConnection(PostgreSqlConnectionString);
        }
    }
}
