using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;

public class FakeClientService : IClientService
{
    // simulation db with simple List of Clients
    public List<Client> _db = new();
    public bool CreateCalled { get; private set; }
    public bool DeleteCalled { get; private set; }
    public bool UpdateCalled { get; private set; }

    public Task Create(Client client)
    {
        CreateCalled = true;
        _db.Add(client); 
        return Task.CompletedTask;
    }

    public Task Update(Client client)
    {
        UpdateCalled = true;
        var existing = _db.FirstOrDefault(c => c.ID == client.ID);
        if (existing != null)
        {
            existing.Name = client.Name;
            existing.LastName = client.LastName;
            existing.Age = client.Age;
            existing.Address = client.Address;
        }
        return Task.CompletedTask;
    }

    public Task Delete(int id)
    {
        DeleteCalled = true;
        var client = _db.FirstOrDefault(c => c.ID == id);
        if (client != null) _db.Remove(client);
        return Task.CompletedTask;
    }

    public Task<List<Client>> GetAllAsync() => Task.FromResult(_db.ToList());

    public Task<Client?> GetByIdAsync(int id) =>
        Task.FromResult(_db.FirstOrDefault(c => c.ID == id));
}