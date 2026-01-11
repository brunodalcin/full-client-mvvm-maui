using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.ViewModel;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace developer_evaluation_mvvm_di.Tests;

public class ClientTests
{
    private ClientDetailViewModel CreateVm()
    {
        return new ClientDetailViewModel(
            new FakeClientService(),
            new ObservableCollection<Client>()
        );
    }

    [Theory]
    [Trait("Category", "Validation")]
    // cenarios that SHOULD get an error
    [InlineData(null, "Dalcin", 24, "A Street", "Name is mandatory")]
    [InlineData("Bruno", null, 24, "A Street", "LastName is mandatory")]
    [InlineData("Bruno1", "Dalcin", 24, "A Street", "Name cannot contain numbers or special characters")]
    [InlineData("Bruno", "Dalcin", 101, "A Street", "Age must be between 1 and 100")]
    public void Validation_ShouldFindSpecificError_WhenDataIsInvalid(
        string name, string lastName, int age, string address, string expectedError)
    {
        var vm = CreateVm();
        vm.Name = name;
        vm.LastName = lastName;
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
        var vm = CreateVm();
        vm.Name = "Bruno";
        vm.LastName = "Dalcin";
        vm.Age = 22;
        vm.Address = "A Street";

        var context = new ValidationContext(vm);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(vm, context, results, true);

        Assert.True(isValid, "A ViewModel deveria ser válida com estes dados.");
        Assert.Empty(results);
    }
}