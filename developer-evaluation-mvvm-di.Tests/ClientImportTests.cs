using developer_evaluation_mvvm_di.Services.ClientImport;

namespace developer_evaluation_mvvm_di.Tests;

public class ClientImportTests
{
    private static ClientImportRequest CreateRequest(string content, char separator = ';')
    {
        return new ClientImportRequest
        {
            FileContent = content,
            Options = new ClientImportOptions
            {
                Format = ClientImportFormat.Csv,
                Separator = separator
            }
        };
    }

    [Fact]
    [Trait("Category", "Import")]
    public async Task Import_ShouldSaveAllClients_WhenEveryLineIsValid()
    {
        var clientService = new FakeClientService();
        var importService = new ClientImportService(clientService);

        var result = await importService.ImportAsync(CreateRequest("Bruno;Dalcin;24;A Street\nMaria;Silva;30;B Street"));

        Assert.True(result.Success);
        Assert.Equal(2, result.Clients.Count);
        Assert.Equal(2, clientService._db.Count);
        Assert.Equal("Bruno", clientService._db[0].Name);
        Assert.Equal("Maria", clientService._db[1].Name);
    }

    [Fact]
    [Trait("Category", "Import")]
    public async Task Import_ShouldIgnoreEmptyLines_WhenFileContainsBlankRows()
    {
        var clientService = new FakeClientService();
        var importService = new ClientImportService(clientService);

        var result = await importService.ImportAsync(CreateRequest("\nBruno;Dalcin;24;A Street\n\n"));

        Assert.True(result.Success);
        Assert.Single(result.Clients);
        Assert.Single(clientService._db);
    }

    [Theory]
    [Trait("Category", "Import")]
    [InlineData("Bruno;Dalcin;24", "Expected 4 fields")]
    [InlineData("Bruno1;Dalcin;24;A Street", "Name cannot contain numbers or special characters")]
    [InlineData("Bruno;Dalcin;101;A Street", "Age must be between 1 and 100")]
    [InlineData("Bruno;Dalcin;abc;A Street", "Age must be a number")]
    public async Task Import_ShouldReturnErrorsAndSaveNothing_WhenAnyLineIsInvalid(string content, string expectedError)
    {
        var clientService = new FakeClientService();
        var importService = new ClientImportService(clientService);

        var result = await importService.ImportAsync(CreateRequest(content));

        Assert.False(result.Success);
        Assert.Empty(result.Clients);
        Assert.Empty(clientService._db);
        Assert.Contains(result.Errors, error => error.Error.Contains(expectedError));
    }

    [Fact]
    [Trait("Category", "Import")]
    public async Task Import_ShouldBeAtomic_WhenOneLineIsInvalid()
    {
        var clientService = new FakeClientService();
        var importService = new ClientImportService(clientService);

        var result = await importService.ImportAsync(CreateRequest("Bruno;Dalcin;24;A Street\nMaria;Silva;0;B Street"));

        Assert.False(result.Success);
        Assert.Empty(result.Clients);
        Assert.Empty(clientService._db);
    }

    [Fact]
    [Trait("Category", "Import")]
    public async Task Import_ShouldUseSelectedSeparator_WhenParsingFile()
    {
        var clientService = new FakeClientService();
        var importService = new ClientImportService(clientService);

        var result = await importService.ImportAsync(CreateRequest("Bruno|Dalcin|24|A Street", '|'));

        Assert.True(result.Success);
        Assert.Single(clientService._db);
    }
}
