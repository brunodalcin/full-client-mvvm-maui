using Dapper;
using developer_evaluation_mvvm_di.Data;
using developer_evaluation_mvvm_di.Model;

namespace developer_evaluation_mvvm_di.Services
{
    public class ClientService : IClientService
    {
        private const string SelectAllSql = """
            SELECT id AS ID, name AS Name, lastname AS LastName, age AS Age, address AS Address
            FROM clients
            ORDER BY id;
            """;

        private const string SelectByIdSql = """
            SELECT id AS ID, name AS Name, lastname AS LastName, age AS Age, address AS Address
            FROM clients
            WHERE id = @Id;
            """;

        private const string InsertSql = """
            INSERT INTO clients (name, lastname, age, address)
            VALUES (@Name, @LastName, @Age, @Address)
            RETURNING id;
            """;

        private const string UpdateSql = """
            UPDATE clients
            SET name = @Name,
                lastname = @LastName,
                age = @Age,
                address = @Address
            WHERE id = @ID;
            """;

        private const string DeleteSql = """
            DELETE FROM clients
            WHERE id = @Id;
            """;

        private readonly DbContext dbContext;
        private readonly Lazy<Task> initializeTask;

        public ClientService(DbContext dbContext, IPostgreSqlInitializer postgreSqlInitializer)
        {
            this.dbContext = dbContext;
            initializeTask = new Lazy<Task>(() => postgreSqlInitializer.InitializeAsync());
        }

        public async Task<List<Client>> GetAllAsync()
        {
            await initializeTask.Value;
            await using var connection = dbContext.CreatePostgreSqlConnection();
            var clients = await connection.QueryAsync<Client>(SelectAllSql);
            return clients.ToList();
        }

        public async Task<Client?> GetByIdAsync(int id)
        {
            await initializeTask.Value;
            await using var connection = dbContext.CreatePostgreSqlConnection();
            return await connection.QueryFirstOrDefaultAsync<Client>(SelectByIdSql, new { Id = id });
        }

        public async Task Create(Client client)
        {
            await initializeTask.Value;
            await using var connection = dbContext.CreatePostgreSqlConnection();
            client.ID = await connection.ExecuteScalarAsync<int>(InsertSql, client);
        }

        public async Task CreateMany(IEnumerable<Client> clients)
        {
            await initializeTask.Value;
            await using var connection = dbContext.CreatePostgreSqlConnection();
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            foreach (var client in clients)
            {
                client.ID = await connection.ExecuteScalarAsync<int>(
                    new CommandDefinition(InsertSql, client, transaction: transaction));
            }

            await transaction.CommitAsync();
        }

        public async Task Update(Client client)
        {
            await initializeTask.Value;
            await using var connection = dbContext.CreatePostgreSqlConnection();
            await connection.ExecuteAsync(UpdateSql, client);
        }

        public async Task Delete(int id)
        {
            await initializeTask.Value;
            await using var connection = dbContext.CreatePostgreSqlConnection();
            await connection.ExecuteAsync(DeleteSql, new { Id = id });
        }
    }

}
