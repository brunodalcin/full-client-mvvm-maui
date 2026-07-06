using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.Services;

namespace developer_evaluation_mvvm_di.Services.ClientImport
{
    public class ClientImportService : IClientImportService
    {
        private readonly IClientService clientService;

        public ClientImportService(IClientService clientService)
        {
            this.clientService = clientService;
        }

        public async Task<ClientImportResult> ImportAsync(ClientImportRequest request, CancellationToken cancellationToken = default)
        {
            var result = await Task.Run(() => ParseAndValidate(request, cancellationToken), cancellationToken);

            if (!result.Success)
                return result;

            cancellationToken.ThrowIfCancellationRequested();
            await clientService.CreateMany(result.Clients);

            return result;
        }

        private static ClientImportResult ParseAndValidate(ClientImportRequest request, CancellationToken cancellationToken)
        {
            var clients = new List<Client>();
            var errors = new List<ClientImportError>();
            var lines = request.FileContent.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            for (int index = 0; index < lines.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var line = lines[index];
                var lineNumber = index + 1;

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var fields = line.Split(request.Options.Separator).Select(field => field.Trim()).ToArray();

                if (fields.Length != 4)
                {
                    errors.Add(CreateError(lineNumber, line, $"Expected 4 fields in order Name, LastName, Age, Address; found {fields.Length}."));
                    continue;
                }

                var name = fields[0];
                var lastName = fields[1];
                var ageText = fields[2];
                var address = fields[3];

                ValidateRequiredText(errors, lineNumber, line, name, ClientValidationRules.NameRequiredMessage);
                ValidateRequiredText(errors, lineNumber, line, lastName, ClientValidationRules.LastNameRequiredMessage);
                ValidateRequiredText(errors, lineNumber, line, address, ClientValidationRules.AddressRequiredMessage);

                if (!string.IsNullOrWhiteSpace(name) && !ClientValidationRules.IsValidName(name))
                    errors.Add(CreateError(lineNumber, line, ClientValidationRules.NameInvalidMessage));

                if (!string.IsNullOrWhiteSpace(lastName) && !ClientValidationRules.IsValidName(lastName))
                    errors.Add(CreateError(lineNumber, line, ClientValidationRules.LastNameInvalidMessage));

                if (!int.TryParse(ageText, out var age))
                {
                    errors.Add(CreateError(lineNumber, line, "Age must be a number."));
                    continue;
                }

                if (!ClientValidationRules.IsValidAge(age))
                    errors.Add(CreateError(lineNumber, line, ClientValidationRules.AgeRangeMessage));

                clients.Add(new Client
                {
                    Name = name,
                    LastName = lastName,
                    Age = age,
                    Address = address
                });
            }

            return new ClientImportResult
            {
                Clients = errors.Count == 0 ? clients : new List<Client>(),
                Errors = errors
            };
        }

        private static void ValidateRequiredText(List<ClientImportError> errors, int lineNumber, string line, string value, string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(value))
                errors.Add(CreateError(lineNumber, line, errorMessage));
        }

        private static ClientImportError CreateError(int lineNumber, string line, string error)
        {
            return new ClientImportError
            {
                LineNumber = lineNumber,
                RawLine = line,
                Error = error
            };
        }
    }
}
