using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;
using developer_evaluation_mvvm_di.Services.ClientImport;
using System.Collections.ObjectModel;

namespace developer_evaluation_mvvm_di.ViewModel
{
    public partial class ClientListViewModel : ObservableObject
    {
        private readonly IClientService clientService;
        private readonly IClientImportService clientImportService;
        private readonly INavigationService navigationService;
        private readonly IDialogService dialogService;
        private readonly IFilePickerService filePickerService;
        private readonly IImportOptionsDialogService importOptionsDialogService;

        public string Title { get; } = "Clients";

        public ObservableCollection<Client> Clients { get; } = new();

        [ObservableProperty]
        private Client? selectedClient;

        [ObservableProperty]
        private bool isEditMode;

        [ObservableProperty]
        private bool isClientFormVisible;

        public ClientListViewModel(
            IClientService clientService,
            IClientImportService clientImportService,
            INavigationService navigationService,
            IDialogService dialogService,
            IFilePickerService filePickerService,
            IImportOptionsDialogService importOptionsDialogService)
        {
            this.clientService = clientService;
            this.clientImportService = clientImportService;
            this.navigationService = navigationService;
            this.dialogService = dialogService;
            this.filePickerService = filePickerService;
            this.importOptionsDialogService = importOptionsDialogService;
        }

        [RelayCommand]
        private async Task GetClients()
        {
            Clients.Clear();
            var result = await clientService.GetAllAsync();

            foreach (var client in result)
                Clients.Add(client);
        }

        [RelayCommand]
        private Task AddClient()
        {
            return navigationService.OpenClientDetailAsync();
        }

        [RelayCommand]
        private Task UpdateClient(Client client)
        {
            return navigationService.OpenClientDetailAsync(client);
        }

        [RelayCommand]
        private async Task DeleteClient(Client? client)
        {
            if (client == null) return;

            bool isDeleting = await dialogService.ConfirmAsync(
                "Delete",
                $"Are you sure you want to delete the client: {client.Name}?",
                "OK",
                "Cancel");

            if (!isDeleting)
                return;

            await clientService.Delete(client.ID);
            Clients.Remove(client);
        }

        [RelayCommand]
        private async Task ImportClients()
        {
            var options = await importOptionsDialogService.ShowAsync();
            if (options == null)
                return;

            var fileContent = await filePickerService.PickFileContentAsync(options.Format);
            if (fileContent == null)
            {
                await dialogService.AlertAsync("Import", "No valid import file was selected.", "OK");
                return;
            }

            var result = await clientImportService.ImportAsync(new ClientImportRequest
            {
                FileContent = fileContent,
                Options = options
            });

            if (!result.Success)
            {
                await dialogService.AlertAsync("Import failed", BuildImportErrorMessage(result), "OK");
                return;
            }

            await GetClients();
            await dialogService.AlertAsync("Import", $"{result.Clients.Count} clients imported successfully.", "OK");
        }

        private static string BuildImportErrorMessage(ClientImportResult result)
        {
            var errors = result.Errors
                .Take(10)
                .Select(error => $"Line {error.LineNumber}: {error.Error}");

            var message = "No clients were imported because the file has invalid lines.\n\n" + string.Join("\n", errors);

            if (result.Errors.Count > 10)
                message += $"\n...and {result.Errors.Count - 10} more errors.";

            return message;
        }
    }
}
