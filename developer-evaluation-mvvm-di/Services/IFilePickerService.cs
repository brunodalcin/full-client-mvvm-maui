using developer_evaluation_mvvm_di.Services.ClientImport;

namespace developer_evaluation_mvvm_di.Services
{
    public interface IFilePickerService
    {
        Task<string?> PickFileContentAsync(ClientImportFormat format);
    }
}
