using developer_evaluation_mvvm_di.Model;

//declaring the comportament of the client import service, the request and the result, helping testability 
namespace developer_evaluation_mvvm_di.Services.ClientImport
{
    public enum ClientImportFormat
    {
        Csv,
        Txt
    }

    public sealed class ClientImportOptions
    {
        public ClientImportFormat Format { get; init; }
        public char Separator { get; init; }
    }

    public sealed class ClientImportRequest
    {
        public string FileContent { get; init; } = string.Empty;
        public ClientImportOptions Options { get; init; } = new();
    }

    public sealed class ClientImportError
    {
        public int LineNumber { get; init; }
        public string RawLine { get; init; } = string.Empty;
        public string Error { get; init; } = string.Empty;
    }

    public sealed class ClientImportResult
    {
        public bool Success => Errors.Count == 0;
        public List<Client> Clients { get; init; } = new();
        public List<ClientImportError> Errors { get; init; } = new();
    }
}
