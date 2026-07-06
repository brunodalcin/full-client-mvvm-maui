using CommunityToolkit.Mvvm.Input;
using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.ViewModel;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace developer_evaluation_mvvm_di.Tests;
public class ClientTests
{
    private readonly FakeClientService _fakeService;
    private readonly FakeDialogService _dialogService;
    private readonly FakeNavigationService _navigationService;

    public ClientTests()
    {
        _fakeService = new FakeClientService();
        _dialogService = new FakeDialogService();
        _navigationService = new FakeNavigationService();
    }
    private ClientDetailViewModel CreateDetailVm()
    {
        return new ClientDetailViewModel(_fakeService, _dialogService, _navigationService);
    }

    [Theory]
    [Trait("Category", "Validation")]
    // cenarios that SHOULD get an error
    [InlineData(null, "Dalcin", 24, "A Street", "Name is mandatory")]
    [InlineData("Bruno", null, 24, "A Street", "LastName is mandatory")]
    [InlineData("Bruno1", "Dalcin", 24, "A Street", "Name cannot contain numbers or special characters")]
    [InlineData("Bruno", "Dalcin", 101, "A Street", "Age must be between 1 and 100")]
    public void Validation_ShouldFindSpecificError_WhenDataIsInvalid(string? name, string? lastName, int age, string address, string expectedError)
    {
        var vm = CreateDetailVm();
        vm.Name = name!;
        vm.LastName = lastName!;
        vm.Age = age;
        vm.Address = address;

        var context = new ValidationContext(vm);
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(vm, context, results, true);
        Assert.Contains(results, r => r.ErrorMessage == expectedError);
    }

    [Fact]
    [Trait("Category", "Validation")]
    public void Validation_ShouldHaveNoErrors_WhenDataIsValid()
    {
        var vm = CreateDetailVm();
        vm.Name = "Bruno";
        vm.LastName = "Dalcin";
        vm.Age = 24;
        vm.Address = "A Street";

        var context = new ValidationContext(vm);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(vm, context, results, true);

        Assert.True(isValid, "Should be valid with this data.");
        Assert.Empty(results);
    }

    [Fact]
    [Trait("Category", "CRUD")]
    public async Task Full_Lifecycle_Test()
    {
        var fakeService = new FakeClientService();
        var vm = new ClientListViewModel(
            fakeService,
            new FakeClientImportService(),
            new FakeNavigationService(),
            new FakeDialogService(),
            new FakeFilePickerService(),
            new FakeImportOptionsDialogService());
        var testClient = new Client { Name = "Test", LastName = "User", Age=20, Address="A Street" };

        // CREATE
        await fakeService.Create(testClient); 
        vm.Clients.Add(testClient);
        Assert.Contains(testClient, vm.Clients);

        // UPDATE
        testClient.Name = "Updated";
        await fakeService.Update(testClient);
        var updatedClient = vm.Clients.FirstOrDefault(c => c.ID == testClient.ID);
        Assert.NotNull(updatedClient);
        Assert.Equal(testClient.Name, updatedClient.Name);
        
        // DELETE
        await fakeService.Delete(testClient.ID);
        vm.Clients.Remove(testClient);

        Assert.Empty(vm.Clients); // should be removed
        Assert.True(fakeService.DeleteCalled); // should be warned
    }
}
