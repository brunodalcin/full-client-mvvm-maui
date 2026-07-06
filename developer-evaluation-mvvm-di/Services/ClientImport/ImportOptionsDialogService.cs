namespace developer_evaluation_mvvm_di.Services.ClientImport
{
    public class ImportOptionsDialogService : IImportOptionsDialogService
    {
        public async Task<ClientImportOptions?> ShowAsync()
        {
            var page = Application.Current!.Windows[0].Page!;

            await page.DisplayAlert(
                "Client Import Format",
                "Each line must follow this order without a header:\n\nName;LastName;Age;Address\n\nExample:\nBruno;Dalcin;24;A Street",
                "OK");

            var format = await page.DisplayActionSheet("File format", "Cancel", null, "CSV", "TXT");
            if (format == null || format == "Cancel")
                return null;

            var separator = await page.DisplayActionSheet("Field separator", "Cancel", null, ";", ",");
            if (separator == null || separator == "Cancel")
                return null;

            return new ClientImportOptions
            {
                Format = format == "CSV" ? ClientImportFormat.Csv : ClientImportFormat.Txt,
                Separator = separator[0]
            };
        }
    }
}
