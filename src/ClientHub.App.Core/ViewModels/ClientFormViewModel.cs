using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

/// <summary>Creates or edits a client. The rules live on the server; this screen shows each answer next to its field.</summary>
public sealed partial class ClientFormViewModel(IClientHubApi api, INavigator navigator) : ScreenViewModel(navigator)
{
    private Guid? _clientId;
    private uint? _version;

    public string Title => _clientId is null ? "New client" : "Edit client";

    [ObservableProperty]
    public partial string FirstName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LastName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? BirthDate { get; set; }

    [ObservableProperty]
    public partial string Address { get; set; } = string.Empty;

    [ObservableProperty]
    public partial FieldErrors Errors { get; private set; } = FieldErrors.None;

    /// <summary>Someone saved this client after it was opened here. Saving is pointless until it is reloaded.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsStale { get; private set; }

    private bool CanSave => !IsStale;

    /// <summary>Prepares the form: empty without an id, filled with the client otherwise.</summary>
    [RelayCommand]
    private Task Load(Guid? clientId)
    {
        _clientId = clientId;
        OnPropertyChanged(nameof(Title));
        return clientId is null ? Task.CompletedTask : Reload();
    }

    /// <summary>Discards what was typed and shows what is on the server.</summary>
    [RelayCommand]
    private Task Reload() => FetchAsync(async () =>
    {
        var client = await api.GetClientAsync(_clientId!.Value);
        FirstName = client.FirstName;
        LastName = client.LastName;
        Email = client.Email;
        Phone = client.Phone ?? string.Empty;
        BirthDate = client.BirthDate.ToDateTime(TimeOnly.MinValue);
        Address = client.Address;
        _version = client.Version;
        IsStale = false;
        Errors = FieldErrors.None;
    });

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        var saved = await ChangeAsync(async () =>
        {
            Errors = FieldErrors.None;
            var request = new SaveClientRequest(
                FirstName, LastName, Email, Phone,
                BirthDate is { } date ? DateOnly.FromDateTime(date) : null,
                Address, _version);

            if (_clientId is { } id)
                await api.UpdateClientAsync(id, request);
            else
                await api.CreateClientAsync(request);
        });

        if (saved)
            await Navigator.GoBackAsync();
    }

    [RelayCommand]
    private Task Cancel() => Navigator.GoBackAsync();

    protected override void OnFailure(ApiException exception)
    {
        if (exception.Code == ProblemCodes.EmailTaken)
            Errors = new(new Dictionary<string, string> { [nameof(Email)] = exception.Message });
        else if (exception.Failure == ApiFailure.Validation)
            Errors = new(exception.FieldErrors);

        IsStale = exception.Code == ProblemCodes.StaleVersion;
    }
}

/// <summary>Messages by field name. A field without a problem gives null, which is what a binding needs.</summary>
public sealed class FieldErrors(IReadOnlyDictionary<string, string> messages)
{
    public static FieldErrors None { get; } = new(new Dictionary<string, string>());

    public string? this[string field] => messages.GetValueOrDefault(field);
}
