namespace developer_evaluation_mvvm_di.Services
{
    public class DialogService : IDialogService
    {
        public Task AlertAsync(string title, string message, string cancel)
        {
            return Application.Current!.Windows[0].Page!.DisplayAlert(title, message, cancel);
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
        {
            return Application.Current!.Windows[0].Page!.DisplayAlert(title, message, accept, cancel);
        }
    }
}
