namespace developer_evaluation_mvvm_di.Services.ClientImport
{
    public interface IClientImportService
    {
        Task<ClientImportResult> ImportAsync(ClientImportRequest request, CancellationToken cancellationToken = default);
    }
}
