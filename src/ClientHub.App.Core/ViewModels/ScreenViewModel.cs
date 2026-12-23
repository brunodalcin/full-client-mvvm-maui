using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

/// <summary>
/// What every screen shares: a busy flag, one error message and what to do when a call fails.
/// Screens describe the work; <see cref="FetchAsync"/> and <see cref="ChangeAsync"/> deal with everything that can go wrong around it.
/// </summary>
public abstract partial class ScreenViewModel(INavigator navigator) : ObservableObject
{
    private Func<Task>? _retry;
    private int _operation;

    protected INavigator Navigator { get; } = navigator;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsBusy { get; private set; }

    public bool IsIdle => !IsBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; protected set; }

    public bool HasError => ErrorMessage is not null;

    /// <summary>True when the last failure may go away by itself, so the screen can offer "Try again".</summary>
    [ObservableProperty]
    public partial bool CanRetry { get; private set; }

    /// <summary>
    /// Fetches something. Offers "Try again" when it fails for a passing reason, and replaces whatever
    /// fetch was still running, so the screen always ends up showing the latest request.
    /// </summary>
    protected Task<bool> FetchAsync(Func<Task> fetch) => RunAsync(fetch, retry: fetch);

    /// <summary>
    /// Changes something. Ignored while the screen is busy, because a second tap must not save twice.
    /// Reload in a separate <see cref="FetchAsync"/>: otherwise "Try again" would repeat a change that worked.
    /// </summary>
    protected Task<bool> ChangeAsync(Func<Task> change) => IsBusy ? Task.FromResult(false) : RunAsync(change, retry: null);

    private async Task<bool> RunAsync(Func<Task> work, Func<Task>? retry)
    {
        var operation = ++_operation;
        IsBusy = true;
        ErrorMessage = null;
        CanRetry = false;
        try
        {
            await work();
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (ApiException) when (operation != _operation && retry is not null)
        {
            // A newer fetch took over, so how this one ended no longer matters. A failed change always does.
            return false;
        }
        catch (ApiException exception) when (exception.Failure == ApiFailure.SessionEnded && EndsSession)
        {
            await Navigator.GoToLoginAsync();
            return false;
        }
        catch (ApiException exception)
        {
            ErrorMessage = exception.Message;
            _retry = retry;
            CanRetry = retry is not null && exception.Failure is (ApiFailure.Unreachable or ApiFailure.Unexpected);
            OnFailure(exception);
            return false;
        }
        finally
        {
            if (operation == _operation)
                IsBusy = false;
        }
    }

    /// <summary>Whether a refused session sends the user to the login screen. Not true on the login screen itself.</summary>
    protected virtual bool EndsSession => true;

    /// <summary>Lets a screen react to a failure beyond showing its message.</summary>
    protected virtual void OnFailure(ApiException exception)
    {
    }

    [RelayCommand]
    private Task Retry() => _retry is null ? Task.CompletedTask : FetchAsync(_retry);
}
