using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

public sealed partial class ClientDetailViewModel(
    IClientHubApi api, INavigator navigator, IDialogs dialogs, TimeProvider timeProvider) : ScreenViewModel(navigator)
{
    private Guid _clientId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullName))]
    [NotifyPropertyChangedFor(nameof(StatusAction))]
    [NotifyPropertyChangedFor(nameof(CanSchedule))]
    [NotifyPropertyChangedFor(nameof(OpenFollowUps))]
    [NotifyPropertyChangedFor(nameof(ClosedFollowUps))]
    public partial ClientResponse? Client { get; private set; }

    public string FullName => Client is null ? string.Empty : $"{Client.FirstName} {Client.LastName}";

    /// <summary>The single status change available from here, as the label of its button.</summary>
    public string StatusAction => Client?.Status switch
    {
        ClientStatus.Lead => "Activate",
        ClientStatus.Active => "Deactivate",
        ClientStatus.Inactive => "Reactivate",
        _ => string.Empty,
    };

    public bool CanSchedule => Client is { Status: not ClientStatus.Inactive };
    public bool CanArchive => api.CurrentUser?.IsAdmin == true;

    public IReadOnlyList<FollowUpResponse> OpenFollowUps =>
        Client?.FollowUps.Where(IsOpen).OrderBy(followUp => followUp.DueOn).ToList() ?? [];

    public IReadOnlyList<FollowUpResponse> ClosedFollowUps =>
        Client?.FollowUps.Where(followUp => !IsOpen(followUp)).ToList() ?? [];

    // --- New interaction

    public IReadOnlyList<InteractionType> InteractionTypes { get; } = Enum.GetValues<InteractionType>();

    [ObservableProperty]
    public partial InteractionType NewInteractionType { get; set; } = InteractionType.Call;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LogInteractionCommand))]
    public partial string NewInteractionSummary { get; set; } = string.Empty;

    private bool CanLogInteraction => !string.IsNullOrWhiteSpace(NewInteractionSummary);

    // --- New follow-up

    [ObservableProperty]
    public partial IReadOnlyList<UserSummary> Users { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScheduleFollowUpCommand))]
    public partial string NewFollowUpTitle { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScheduleFollowUpCommand))]
    public partial DateTime? NewFollowUpDate { get; set; } = timeProvider.GetLocalNow().Date.AddDays(1);

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScheduleFollowUpCommand))]
    public partial UserSummary? NewFollowUpAssignee { get; set; }

    private bool CanScheduleFollowUp =>
        !string.IsNullOrWhiteSpace(NewFollowUpTitle) && NewFollowUpDate is not null && NewFollowUpAssignee is not null;

    [RelayCommand]
    private Task Load(Guid clientId)
    {
        _clientId = clientId;
        return ReloadAsync();
    }

    [RelayCommand]
    private Task Edit() => Navigator.OpenClientFormAsync(_clientId);

    [RelayCommand]
    private async Task ChangeStatus()
    {
        if (Client is null)
            return;

        var target = Client.Status == ClientStatus.Active ? ClientStatus.Inactive : ClientStatus.Active;
        if (target == ClientStatus.Inactive && OpenFollowUps.Count > 0 &&
            !await dialogs.ConfirmAsync("Deactivate client", $"This cancels {Wording.Count(OpenFollowUps.Count, "open follow-up")}.", "Deactivate"))
            return;

        await ChangeAndReloadAsync(() => api.ChangeStatusAsync(_clientId, target));
    }

    [RelayCommand]
    private async Task Archive()
    {
        if (!await dialogs.ConfirmAsync("Archive client", $"{FullName} will leave every list. The history is kept.", "Archive"))
            return;

        if (await ChangeAsync(() => api.ArchiveClientAsync(_clientId)))
            await Navigator.GoBackAsync();
    }

    [RelayCommand(CanExecute = nameof(CanLogInteraction))]
    private async Task LogInteraction()
    {
        if (await ChangeAsync(() => api.LogInteractionAsync(_clientId, new(NewInteractionType, NewInteractionSummary))))
        {
            NewInteractionSummary = string.Empty;
            await ReloadAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanScheduleFollowUp))]
    private async Task ScheduleFollowUp()
    {
        var request = new ScheduleFollowUpRequest(
            NewFollowUpTitle, DateOnly.FromDateTime(NewFollowUpDate!.Value), NewFollowUpAssignee!.Id);
        if (await ChangeAsync(() => api.ScheduleFollowUpAsync(_clientId, request)))
        {
            NewFollowUpTitle = string.Empty;
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private Task CompleteFollowUp(FollowUpResponse followUp) =>
        ChangeAndReloadAsync(() => api.CompleteFollowUpAsync(followUp.Id));

    protected override void OnFailure(ApiException exception)
    {
        // This screen has no message under each field, so say what is wrong instead of pointing at nothing.
        if (exception.Failure == ApiFailure.Validation)
            ErrorMessage = string.Join(" ", exception.FieldErrors.Values);
    }

    private async Task ChangeAndReloadAsync(Func<Task> change)
    {
        if (await ChangeAsync(change))
            await ReloadAsync();
    }

    private Task ReloadAsync() => FetchAsync(async () =>
    {
        Client = await api.GetClientAsync(_clientId);
        if (Users.Count == 0)
        {
            Users = await api.GetUsersAsync();
            NewFollowUpAssignee = Users.FirstOrDefault(user => user.Id == api.CurrentUser?.Id);
        }
    });

    private static bool IsOpen(FollowUpResponse followUp) => followUp.State is FollowUpState.Pending or FollowUpState.Overdue;
}
