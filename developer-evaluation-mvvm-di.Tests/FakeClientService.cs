using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;
using developer_evaluation_mvvm_di.Services.ClientImport;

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

    public Task CreateMany(IEnumerable<Client> clients)
    {
        CreateCalled = true;
        _db.AddRange(clients);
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

public class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;
    public string? LastAlertTitle { get; private set; }
    public string? LastAlertMessage { get; private set; }

    public Task AlertAsync(string title, string message, string cancel)
    {
        LastAlertTitle = title;
        LastAlertMessage = message;
        return Task.CompletedTask;
    }

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        return Task.FromResult(ConfirmResult);
    }
}

public class FakeNavigationService : INavigationService
{
    public Task OpenClientDetailAsync(Client? client = null)
    {
        return Task.CompletedTask;
    }

    public Task CloseModalAsync()
    {
        return Task.CompletedTask;
    }
}

public class FakeClientImportService : IClientImportService
{
    public ClientImportResult Result { get; set; } = new();

    public Task<ClientImportResult> ImportAsync(ClientImportRequest request, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Result);
    }
}

public class FakeFilePickerService : IFilePickerService
{
    public string? FileContent { get; set; }

    public Task<string?> PickFileContentAsync(ClientImportFormat format)
    {
        return Task.FromResult(FileContent);
    }
}

public class FakeImportOptionsDialogService : IImportOptionsDialogService
{
    public ClientImportOptions? Options { get; set; } = new()
    {
        Format = ClientImportFormat.Csv,
        Separator = ';'
    };

    public Task<ClientImportOptions?> ShowAsync()
    {
        return Task.FromResult(Options);
    }
}
