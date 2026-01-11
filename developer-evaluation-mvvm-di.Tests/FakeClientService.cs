using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;

namespace developer_evaluation_mvvm_di.Tests
{
    public class FakeClientService : IClientService
    {
        public bool SaveCalled { get; private set; }
        public bool DeleteCalled { get; private set; }
        public bool UpdateCalled { get; private set; }

        public Task Create(Client client)
        {
            SaveCalled = true;
            return Task.CompletedTask;
        }

        public Task Delete(int id)
        {
            DeleteCalled = true;
            return Task.CompletedTask;
        }

        public Task<List<Client>> GetAllAsync()
        {
            throw new NotImplementedException();
        }

        public Task<Client> GetAsync(int id)
            => Task.FromResult<Client>(null);

        public Task<Client?> GetByIdAsync(int id)
        {
            throw new NotImplementedException();
        }

        public Task Update(Client client)
        {
            DeleteCalled = true;
            return Task.CompletedTask;
        }
    }

}
