using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.App.Core.ViewModels;
using ClientHub.Contracts;

namespace ClientHub.App.Core.Tests;

public class ClientFormViewModelTests
{
    private readonly FakeApi _api = new();
    private readonly FakeNavigator _navigator = new();

    private async Task<ClientFormViewModel> Open(Guid? id)
    {
        var screen = new ClientFormViewModel(_api, _navigator);
        await screen.LoadCommand.ExecuteAsync(id);
        return screen;
    }

    [Fact]
    public async Task A_new_client_starts_empty_and_is_created()
    {
        var screen = await Open(null);
        Assert.Equal("New client", screen.Title);
        screen.FirstName = "Ana";
        screen.BirthDate = new DateTime(1990, 1, 31);

        await screen.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["create"], _api.Calls);
        Assert.Equal(new DateOnly(1990, 1, 31), _api.Saved!.BirthDate);
        Assert.Equal(["back"], _navigator.Visited);
    }

    [Fact]
    public async Task Editing_sends_back_the_version_that_was_read()
    {
        var screen = await Open(_api.Client.Id);
        Assert.Equal("Maria", screen.FirstName);

        await screen.SaveCommand.ExecuteAsync(null);

        Assert.Equal(_api.Client.Version, _api.Saved!.Version);
    }

    [Fact]
    public async Task Server_messages_land_on_their_fields_and_clear_on_the_next_try()
    {
        var screen = await Open(null);
        _api.FailNext = new ApiException(ApiFailure.Validation, "Check.", fieldErrors: new Dictionary<string, string> { ["FirstName"] = "First name is required." });

        await screen.SaveCommand.ExecuteAsync(null);
        Assert.Equal("First name is required.", screen.Errors["FirstName"]);
        Assert.Null(screen.Errors["LastName"]);
        Assert.Empty(_navigator.Visited);

        await screen.SaveCommand.ExecuteAsync(null);
        Assert.Null(screen.Errors["FirstName"]);
    }

    [Fact]
    public async Task A_taken_email_is_shown_on_the_email_field()
    {
        var screen = await Open(null);
        _api.FailNext = new ApiException(ApiFailure.Conflict, "Taken.", ProblemCodes.EmailTaken);

        await screen.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Taken.", screen.Errors["Email"]);
    }

    [Fact]
    public async Task A_stale_form_must_be_reloaded_before_saving()
    {
        var screen = await Open(_api.Client.Id);
        _api.FailNext = new ApiException(ApiFailure.Conflict, "Changed.", ProblemCodes.StaleVersion);
        await screen.SaveCommand.ExecuteAsync(null);
        Assert.False(screen.SaveCommand.CanExecute(null));

        _api.Client = _api.Client with { FirstName = "Newer", Version = 8 };
        await screen.ReloadCommand.ExecuteAsync(null);

        Assert.Equal("Newer", screen.FirstName);
        Assert.True(screen.SaveCommand.CanExecute(null));
    }
}

public class ImportViewModelTests
{
    private static readonly PickedFile File = new("clients.csv", [1]);

    private readonly FakeApi _api = new();

    private ImportViewModel Screen(PickedFile? file) => new(_api, new FakeNavigator(), new FakeFilePicker(file));

    [Fact]
    public async Task Cancelling_the_picker_changes_nothing()
    {
        await Screen(null).PickFileCommand.ExecuteAsync(null);

        Assert.Empty(_api.Calls);
    }

    [Fact]
    public async Task A_good_file_is_previewed_then_imported_once()
    {
        var screen = Screen(File);
        await screen.PickFileCommand.ExecuteAsync(null);
        Assert.Equal("1 clients ready to import.", screen.Summary);

        await screen.ImportCommand.ExecuteAsync(null);

        Assert.True(screen.IsDone);
        Assert.False(screen.ImportCommand.CanExecute(null));
        Assert.Equal(["preview", "import"], _api.Calls);
    }

    [Fact]
    public async Task A_file_with_errors_cannot_be_imported()
    {
        _api.Report = new(2, 1, 1, [new(3, "Email", "Email is required.")], [], false);
        var screen = Screen(File);

        await screen.PickFileCommand.ExecuteAsync(null);

        Assert.True(screen.HasErrors);
        Assert.False(screen.ImportCommand.CanExecute(null));
    }
}
