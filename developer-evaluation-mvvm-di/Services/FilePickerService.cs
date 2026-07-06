using developer_evaluation_mvvm_di.Services.ClientImport;

namespace developer_evaluation_mvvm_di.Services
{
    public class FilePickerService : IFilePickerService
    {
        public async Task<string?> PickFileContentAsync(ClientImportFormat format)
        {
            var extension = format == ClientImportFormat.Csv ? ".csv" : ".txt";
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = $"Select a {extension} client import file"
            });

            if (result == null)
                return null;

            if (!result.FileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return null;

            await using var stream = await result.OpenReadAsync();
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }
    }
}
