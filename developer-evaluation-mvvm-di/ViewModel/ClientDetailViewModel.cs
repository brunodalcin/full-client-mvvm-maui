using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;
using System.ComponentModel.DataAnnotations;
    
namespace developer_evaluation_mvvm_di.ViewModel
{
    public partial class ClientDetailViewModel : ObservableValidator
    {        
        [Required(ErrorMessage = ClientValidationRules.NameRequiredMessage)]
        [RegularExpression(ClientValidationRules.NamePattern, ErrorMessage = ClientValidationRules.NameInvalidMessage)]
        [ObservableProperty]
        private string name = string.Empty;
        
        [Required(ErrorMessage = ClientValidationRules.LastNameRequiredMessage)]
        [RegularExpression(ClientValidationRules.NamePattern, ErrorMessage = ClientValidationRules.LastNameInvalidMessage)]
        [ObservableProperty]
        private string lastName = string.Empty;

        [Required(ErrorMessage = ClientValidationRules.AgeRequiredMessage)]
        [Range(ClientValidationRules.MinAge, ClientValidationRules.MaxAge, ErrorMessage = ClientValidationRules.AgeRangeMessage)]
        [ObservableProperty]
        private int age;

        [Required(ErrorMessage = ClientValidationRules.AddressRequiredMessage)]
        [ObservableProperty]
        private string address = string.Empty;

        public string ValidationMessage =>
            HasErrors
                ? string.Join("\n", GetErrors(null).OfType<ValidationResult>().Select(v => v.ErrorMessage))
                : string.Empty;

        public Client Client { get; private set; } = new();

        public bool IsEditMode => Client.ID != 0;

        private readonly IClientService clientService;
        private readonly IDialogService dialogService;
        private readonly INavigationService navigationService;

        public ClientDetailViewModel(
            IClientService clientService,
            IDialogService dialogService,
            INavigationService navigationService)
        {
            this.clientService = clientService;
            this.dialogService = dialogService;
            this.navigationService = navigationService;

            Initialize(null);

            ErrorsChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(ValidationMessage));
            };
        }

        public void Initialize(Client? client)
        {
            Client = client ?? new Client();
            Name = Client.Name ?? string.Empty;
            LastName = Client.LastName ?? string.Empty;
            Age = Client.Age;
            Address = Client.Address ?? string.Empty;
            OnPropertyChanged(nameof(IsEditMode));
        }

        [RelayCommand]
        private async Task SaveClient()
        {
            ValidateAllProperties();
            if (HasErrors)
                return;

            Client.Name = Name;
            Client.LastName = LastName;
            Client.Age = Age;
            Client.Address = Address;

            if (IsEditMode)
            {
                await clientService.Update(Client);
                await dialogService.AlertAsync("Update", "Client successfully updated!", "OK");
            }
            else
            {
                await clientService.Create(Client);
                await dialogService.AlertAsync("Create", "Client successfully created!", "OK");
            }

            await navigationService.CloseModalAsync();
        }

        [RelayCommand]
        private Task Cancel()
        {
            return navigationService.CloseModalAsync();
        }
    }
}
