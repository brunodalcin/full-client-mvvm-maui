namespace developer_evaluation_mvvm_di.Services.ClientImport
{
    public interface IImportOptionsDialogService
    {
        Task<ClientImportOptions?> ShowAsync();
    }
}
