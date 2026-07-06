using developer_evaluation_mvvm_di.Data;
using developer_evaluation_mvvm_di.Model;
using SQLite;

namespace developer_evaluation_mvvm_di.Services
{
    public class ClientService : IClientService
    {
        private readonly SQLiteAsyncConnection _db;
        private readonly Lazy<Task> initializeTask;

        public ClientService(DbContext dbContext)
        {
            _db = dbContext.Connection;
            initializeTask = new Lazy<Task>(() => _db.CreateTableAsync<Client>());
        }

        public async Task<List<Client>> GetAllAsync()
        {
            await initializeTask.Value;
            return await _db.Table<Client>().ToListAsync();
        }

        public async Task<Client?> GetByIdAsync(int id)
        {
            await initializeTask.Value;
            return await _db.Table<Client>()
                .Where(c => c.ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task Create(Client client)
        {
            await initializeTask.Value;
            await _db.InsertAsync(client);
        }

        public async Task CreateMany(IEnumerable<Client> clients)
        {
            await initializeTask.Value;
            await _db.RunInTransactionAsync(transaction =>
            {
                foreach (var client in clients)
                    transaction.Insert(client);
            });
        }

        public async Task Update(Client client)
        {
            await initializeTask.Value;
            await _db.UpdateAsync(client);
        }

        public async Task Delete(int id)
        {
            await initializeTask.Value;
            await _db.DeleteAsync<Client>(id);
        }
    }

}
