namespace developer_evaluation_mvvm_di.Services
{
    public interface IDialogService
    {
        Task AlertAsync(string title, string message, string cancel);
        Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);
    }
}
