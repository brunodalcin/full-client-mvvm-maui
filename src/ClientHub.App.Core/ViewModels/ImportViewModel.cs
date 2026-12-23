using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

/// <summary>Choose a file, see what is wrong with it, and only then import.</summary>
public sealed partial class ImportViewModel(IClientHubApi api, INavigator navigator, IFilePicker filePicker) : ScreenViewModel(navigator)
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFile))]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial PickedFile? File { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    [NotifyPropertyChangedFor(nameof(HasErrors))]
    [NotifyPropertyChangedFor(nameof(HasSample))]
    [NotifyPropertyChangedFor(nameof(IsDone))]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial ImportReport? Report { get; private set; }

    public bool HasFile => File is not null;
    public bool HasErrors => Report is { ErrorCount: > 0 };
    public bool HasSample => Report is { ErrorCount: 0, Imported: false };
    public bool IsDone => Report is { Imported: true };

    public string Summary => Report switch
    {
        null => string.Empty,
        { Imported: true } => $"{Report.ValidRows} clients imported.",
        { ErrorCount: 0 } => $"{Report.ValidRows} clients ready to import.",
        _ => $"{Report.ErrorCount} problem(s) found. Nothing will be imported until they are fixed.",
    };

    private bool CanImport => File is not null && HasSample;

    [RelayCommand]
    private async Task PickFile()
    {
        if (await filePicker.PickCsvAsync() is not { } file)
            return;

        File = file;
        Report = null;
        await FetchAsync(async () => Report = await api.PreviewImportAsync(file));
    }

    [RelayCommand(CanExecute = nameof(CanImport))]
    private Task Import() => ChangeAsync(async () => Report = await api.ImportAsync(File!));

    [RelayCommand]
    private Task Close() => Navigator.GoBackAsync();
}
